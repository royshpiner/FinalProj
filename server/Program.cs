using System.Security.Claims;
using System.Threading.RateLimiting;
using Dashop.Api.Controllers;
using Dashop.Api.Data;
using Dashop.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<JsonUserStore>();
builder.Services.AddSingleton<JsonStationStore>();
builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddOpenApi();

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

                var userStore = context.HttpContext.RequestServices.GetRequiredService<JsonUserStore>();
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

if (app.Configuration.GetValue<bool>("SeedDemoUsers"))
{
    if (!app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Demo accounts can only be seeded in Development.");
    }

    using var scope = app.Services.CreateScope();
    var store = scope.ServiceProvider.GetRequiredService<JsonUserStore>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AppUser>>();

    var added = await store.SeedDemoUsersAsync(app.Configuration, hasher);
    Console.WriteLine($"Created {added} demo account(s).");
    return;
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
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

app.Run();
