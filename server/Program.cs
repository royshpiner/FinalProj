using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Dashop.Api.Data;
using Microsoft.AspNetCore.Identity;
using Dashop.Api.Services;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddSingleton<JsonUserStore>();
builder.Services.AddSingleton<JsonStationStore>();
builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddOpenApi();

var signingKey = builder.Configuration["AppSettings:Token"]
    ?? throw new InvalidOperationException("Set AppSettings:Token in .NET User Secrets.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(signingKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha512],

            ValidateIssuer = true,
            ValidIssuer = "Dashop.Api",

            ValidateAudience = true,
            ValidAudience = "Dashop.Client",

            ValidateLifetime = true
        };
    });

builder.Services.AddAuthorization();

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

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
