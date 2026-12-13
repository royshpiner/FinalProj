using System.Security.Claims;
using System.Threading.RateLimiting;
using Dashop.Api.Controllers;
using Dashop.Api.Data;
using Dashop.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Confluent.Kafka;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using StackExchange.Redis;
using Dashop.Api.Hubs;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSignalR()
    .AddStackExchangeRedis(options =>
    {
        options.Configuration = CreateRedisOptions(builder.Configuration);
        options.Configuration.ChannelPrefix = RedisChannel.Literal("dashop:signalr:");
    });
builder.Services.AddProblemDetails();
builder.Services.AddScoped<UserStore>();
builder.Services.AddScoped<StationReleaseStore>();
builder.Services.AddScoped<DatabaseInitializer>();
builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddDbContext<DashopDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("MySql")
        ?? throw new InvalidOperationException("Set ConnectionStrings:MySql.");

    options.UseMySQL(connectionString);
});
var migrateDatabase = builder.Configuration.GetValue<bool>("MigrateDatabase");
var seedDemoUsers = builder.Configuration.GetValue<bool>("SeedDemoUsers");
if (migrateDatabase || seedDemoUsers)
{
    if (seedDemoUsers && !builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("Demo accounts can only be seeded in Development.");
    }

    await using var databaseApp = builder.Build();
    await using var scope = databaseApp.Services.CreateAsyncScope();
    var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    if (migrateDatabase)
    {
        await initializer.InitializeAsync(seedDemoUsers, CancellationToken.None);
    }
    else
    {
        await initializer.SeedDemoUsersAsync(CancellationToken.None);
    }

    return;
}
builder.Services.AddOpenApi(options =>
{
    const string bearerScheme = JwtBearerDefaults.AuthenticationScheme;

    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??=
            new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes[bearerScheme] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        };

        return Task.CompletedTask;
    });

    options.AddOperationTransformer((operation, context, _) =>
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var requiresAuthorization = metadata.OfType<IAuthorizeData>().Any();
        var allowsAnonymous = metadata.OfType<IAllowAnonymous>().Any();

        if (requiresAuthorization && !allowsAnonymous)
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(bearerScheme, context.Document)] = []
            });
        }

        return Task.CompletedTask;
    });
});

builder.Services.AddSingleton<IProducer<Null, string>>(services =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var producerConfig = new ProducerConfig
    {
        BootstrapServers = configuration["Kafka:BootstrapServers"]
            ?? throw new InvalidOperationException("Set Kafka:BootstrapServers.")
    };

    return new ProducerBuilder<Null, string>(producerConfig).Build();
});

builder.Services.AddSingleton<NotificationProducer>();

builder.Services.AddSingleton<IConnectionMultiplexer>(services =>
    ConnectionMultiplexer.Connect(
        CreateRedisOptions(services.GetRequiredService<IConfiguration>())));

builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<NotificationConsumer>();

var encodedSigningKey = builder.Configuration["AppSettings:Token"]
    ?? throw new InvalidOperationException("Set AppSettings:Token in .NET User Secrets.");

byte[] signingKey;
try
{
    signingKey = Convert.FromBase64String(encodedSigningKey);
}
catch (FormatException exception)
{
    throw new InvalidOperationException("AppSettings:Token must be Base64 encoded.", exception);
}

if (signingKey.Length < 64)
{
    throw new InvalidOperationException("AppSettings:Token must represent at least 64 bytes.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var request = context.Request;
                // Cookie-authenticated changes require a header that HTML forms cannot send.
                if (!request.Headers.ContainsKey("Authorization") &&
                    (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) ||
                        AuthController.IsBrowserSessionRequest(request)))
                {
                    context.Token = request.Cookies[AuthController.SessionCookieName];
                }

                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var subject = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!Guid.TryParse(subject, out var userId))
                {
                    context.Fail("The session has no valid user ID.");
                    return;
                }

                var userStore = context.HttpContext.RequestServices.GetRequiredService<UserStore>();
                if (!await userStore.ExistsAsync(userId, context.HttpContext.RequestAborted))
                {
                    context.Fail("The account no longer exists.");
                }
            }
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(signingKey),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha512],

            ValidateIssuer = true,
            ValidIssuer = "Dashop.Api",

            ValidateAudience = true,
            ValidAudience = "Dashop.Client",

            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AuthController.LoginRateLimitPolicy, context =>
        RateLimitPartition.GetSlidingWindowLimiter(
            context.Connection.RemoteIpAddress, _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                SegmentsPerWindow = 6,
                QueueLimit = 0
            }));
});
builder.Services.AddSingleton<JwtTokenService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "DASHOP API");
    });
}
else
{
    app.UseExceptionHandler();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationsHub>("/api/hubs/notifications", options =>
{
    options.CloseOnAuthenticationExpiration = true;
});
app.Run();

static ConfigurationOptions CreateRedisOptions(IConfiguration configuration)
{
    var connectionString = configuration.GetConnectionString("Redis")
        ?? throw new InvalidOperationException("Set ConnectionStrings:Redis.");

    var options = ConfigurationOptions.Parse(connectionString);
    options.AbortOnConnectFail = false;
    return options;
}
