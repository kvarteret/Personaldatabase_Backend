using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Models;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Services;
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

            var issuers = new List<string>()
            {
                builder.Configuration["Tokens:Issuer"],
                "http://localhost:53149"
            };

            var audiences = new List<string>()
            {
                builder.Configuration["Tokens:Audience"],
                "http://localhost:4200",
            };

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
                    ValidIssuers = issuers,
                    ValidateAudience = true,
                    ValidAudiences = audiences,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };
            });

            // Add cors for localhost-testing
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("CorsPolicy",
                    builder => builder.WithOrigins("http://localhost:4200")
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .AllowCredentials());
            });

            builder.Services.Configure<Email>(builder.Configuration.GetSection("Email"));
            builder.Services.Configure<Tokens>(builder.Configuration.GetSection("Tokens"));

            var skipSSL = builder.Configuration.GetValue<bool>("LocalTest:skipSSL");
            builder.Services.AddMvc(config =>
            {
                if (!skipSSL)
                {
                    config.SslPort = 44372;
                    config.Filters.Add(new RequireHttpsAttribute());
                }
            })
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
                });

            // Add application builder.Services.
            builder.Services.AddTransient<IEmailSender, MessageSender>();
            builder.Services.AddTransient<ISmsSender, MessageSender>();
            builder.Services.AddTransient<IUserService, UserService>();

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
app.UseAuthentication();

// Populate database with required data
DbInitializer.Initialize(app.Services.GetRequiredService<KvarteretDbContext>(),
    app.Services.GetRequiredService<UserManager<ApplicationUser>>(), app.Services.GetRequiredService<
        RoleManager<ApplicationRole>>()).Wait();

await app.RunAsync();