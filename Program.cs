using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using KvarteretBackend.Authorization;
using KvarteretBackend.Controllers;
using KvarteretBackend.Data;
using KvarteretBackend.Models;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Services;
using KvarteretBackend.Services.MessageSender;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<KvarteretDbContext>(options =>
{
    var connString = builder.Configuration.GetConnectionString("KvarteretConnection");
    options.UseMySql(connString, new MySqlServerVersion("8.0"));
});

builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(config => {
        config.SignIn.RequireConfirmedEmail = false;
        config.User.RequireUniqueEmail = true;
        // Password requirements
        config.Password.RequireDigit = true;
        config.Password.RequiredLength = 6;
        config.Password.RequiredUniqueChars = 1;
        config.Password.RequireLowercase = false;
        config.Password.RequireNonAlphanumeric = false;
        config.Password.RequireUppercase = false;
    })
    .AddEntityFrameworkStores<KvarteretDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options => {
    options.SaveToken = true;
    options.RequireHttpsMetadata = false;
    options.TokenValidationParameters = new TokenValidationParameters()
    {
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Tokens:Key"])),
        NameClaimType = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier",
        ValidateIssuer = true,
        ValidIssuers = new List<string>()
        {
            builder.Configuration["Tokens:Issuer"],
        },
        ValidateAudience = true,
        ValidAudiences = new List<string>()
        {
            builder.Configuration["Tokens:Audience"],
        },
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
    };
});

builder.Services.Configure<VersionOptions>(builder.Configuration.GetSection("Version"));

// Add cors for localhost-testing
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy",
        configurePolicy => configurePolicy.WithOrigins("http://localhost:4200", "http://127.0.0.1:4200", "https://app-personal-frontend-bvdxdrfmabhhbchs.westeurope-01.azurewebsites.net/", "https://personal.kvarteret.no/")
        .AllowAnyMethod()
        .AllowAnyHeader()
        .AllowCredentials());
});

builder.Services.Configure<SmtpEmailSettings>(builder.Configuration.GetSection("Email"));
builder.Services.Configure<Tokens>(builder.Configuration.GetSection("Tokens"));

var skipSsl = builder.Configuration.GetValue<bool>("LocalTest:skipSSL");
builder.Services.AddControllers(config =>
    {
        if (skipSsl) return;
        config.SslPort = 5001;
        config.Filters.Add(new RequireHttpsAttribute());
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });

// =================================================================
// REGISTER SERVICES - Domain Logic
// =================================================================
// Infrastructure services
builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();
builder.Services.AddTransient<IUserService, UserService>();
builder.Services.AddTransient<IPersonalBildeService, PersonalBildeService>();

// Repositories - Data Access Layer
// Why Scoped: One instance per HTTP request, shares DbContext lifecycle
builder.Services.AddScoped<KvarteretBackend.Data.Repositories.IPersonalRepository, KvarteretBackend.Data.Repositories.PersonalRepository>();

// Application Services - Business Logic Layer
// Why Scoped: One instance per HTTP request, can use repositories
builder.Services.AddScoped<KvarteretBackend.Application.Services.IPersonalService, KvarteretBackend.Application.Services.PersonalService>();
builder.Services.AddScoped<KvarteretBackend.Application.Services.IPersonalKortService, KvarteretBackend.Application.Services.PersonalKortService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthConstants.Admin, policy => policy.RequireRole(AuthConstants.Admin));
    options.AddPolicy(AuthConstants.Gruppeadmin, policy => policy.RequireRole(AuthConstants.Gruppeadmin, AuthConstants.Admin));
    options.AddPolicy(AuthConstants.Frivillig, policy => policy.RequireRole(AuthConstants.Frivillig, AuthConstants.Gruppeadmin, AuthConstants.Admin));
});

builder.Services.AddScoped<IAuthorizationHandler, HasGroupAuthorityHandler>();

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 60000000;
    options.BufferBodyLengthLimit = 600000000;
});
builder.Services.AddResponseCaching();

var app = builder.Build();
app.MapControllers();


if (bool.Parse(builder.Configuration["ReturnExceptions"]))
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler();
}

app.UseCors("CorsPolicy");
app.UseResponseCaching(); // Must be called after UseCors
app.UseAuthentication();
app.UseAuthorization();
app.UseSwagger();
app.UseSwaggerUI();

// Populate database with required data
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    DbInitializer.Initialize(
        services.GetRequiredService<KvarteretDbContext>(),
        services.GetRequiredService<UserManager<ApplicationUser>>(),
        services.GetRequiredService<RoleManager<ApplicationRole>>()
    ).Wait();
}

Console.WriteLine("Application starting");
await app.RunAsync();
