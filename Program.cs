using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using KvarteretBackend.Authorization;
using KvarteretBackend.Controllers;
using KvarteretBackend.Data;
using KvarteretBackend.Models;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.ExternalServices.Email;
using KvarteretBackend.ExternalServices.Azure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using KvarteretBackend.Application.Services.Identity;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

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

builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();
builder.Services.AddTransient<IAzureBlobStorageService, AzureBlobStorageService>();
builder.Services.AddTransient<IUserService, UserService>();
builder.Services.AddTransient<KvarteretBackend.Application.Services.Personal.IPersonalBildeService, KvarteretBackend.Application.Services.Personal.PersonalBildeService>();
builder.Services.AddScoped<KvarteretBackend.Data.Repositories.Personal.IPersonalRepository, KvarteretBackend.Data.Repositories.Personal.PersonalRepository>();
builder.Services.AddScoped<KvarteretBackend.Data.Repositories.Grupper.IGrupperRepository, KvarteretBackend.Data.Repositories.Grupper.GrupperRepository>();
builder.Services.AddScoped<KvarteretBackend.Data.Repositories.Kurs.IKursRepository, KvarteretBackend.Data.Repositories.Kurs.KursRepository>();
builder.Services.AddScoped<KvarteretBackend.Data.Repositories.Verv.IVervRepository, KvarteretBackend.Data.Repositories.Verv.VervRepository>();
builder.Services.AddScoped<KvarteretBackend.Data.Repositories.Paarorende.IPaarorendeRepository, KvarteretBackend.Data.Repositories.Paarorende.PaarorendeRepository>();
builder.Services.AddScoped<KvarteretBackend.Data.Repositories.Historie.IHistorieRepository, KvarteretBackend.Data.Repositories.Historie.HistorieRepository>();
builder.Services.AddScoped<KvarteretBackend.Data.Repositories.Historie.IHistorieKursRepository, KvarteretBackend.Data.Repositories.Historie.HistorieKursRepository>();
builder.Services.AddScoped<KvarteretBackend.Data.Repositories.Personal.IPersonalKortRepository, KvarteretBackend.Data.Repositories.Personal.PersonalKortRepository>();
builder.Services.AddScoped<KvarteretBackend.Data.Repositories.Media.IPersonalBildeRepository, KvarteretBackend.Data.Repositories.Media.PersonalBildeRepository>();
builder.Services.AddScoped<KvarteretBackend.Data.Repositories.Media.IPersonalFilRepository, KvarteretBackend.Data.Repositories.Media.PersonalFilRepository>();
builder.Services.AddScoped<KvarteretBackend.Application.Services.Search.ISearchService, KvarteretBackend.Application.Services.Search.SearchService>();
builder.Services.AddScoped<KvarteretBackend.Application.Services.Personal.IPersonalService, KvarteretBackend.Application.Services.Personal.PersonalService>();
builder.Services.AddScoped<KvarteretBackend.Application.Services.Personal.IPersonalKortService, KvarteretBackend.Application.Services.Personal.PersonalKortService>();
builder.Services.AddScoped<KvarteretBackend.Application.Services.Personal.IBildeManagementService, KvarteretBackend.Application.Services.Personal.BildeManagementService>();
builder.Services.AddScoped<KvarteretBackend.Application.Services.Personal.IFilManagementService, KvarteretBackend.Application.Services.Personal.FilManagementService>();
builder.Services.AddScoped<KvarteretBackend.Application.Services.Historie.IHistorieService, KvarteretBackend.Application.Services.Historie.HistorieService>();
builder.Services.AddScoped<KvarteretBackend.Application.Services.Historie.IHistorieKursService, KvarteretBackend.Application.Services.Historie.HistorieKursService>();
builder.Services.AddScoped<KvarteretBackend.Application.Services.Grupper.IGrupperService, KvarteretBackend.Application.Services.Grupper.GrupperService>();
builder.Services.AddScoped<KvarteretBackend.Application.Services.Kurs.IKursService, KvarteretBackend.Application.Services.Kurs.KursService>();
builder.Services.AddScoped<KvarteretBackend.Application.Services.Verv.IVervService, KvarteretBackend.Application.Services.Verv.VervService>();
builder.Services.AddScoped<KvarteretBackend.Application.Services.Paarorende.IPaarorendeService, KvarteretBackend.Application.Services.Paarorende.PaarorendeService>();
builder.Services.AddScoped<KvarteretBackend.Application.Services.Internkort.IDigitalInternkortService, KvarteretBackend.Application.Services.Internkort.DigitalInternkortService>();

var firebaseCredentialPath = builder.Configuration["Firebase:CredentialPath"];
if (!string.IsNullOrEmpty(firebaseCredentialPath) && System.IO.File.Exists(firebaseCredentialPath))
{
    var firebaseCredential = GoogleCredential.FromFile(firebaseCredentialPath);
    FirebaseApp.Create(new AppOptions { Credential = firebaseCredential });
}

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Kvarteret Backend API",
        Version = "v1"
    });

    var jwtScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT Authorization header. Example: \"Bearer {token}\""
    };

    options.AddSecurityDefinition("Bearer", jwtScheme);
    options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        { new OpenApiSecuritySchemeReference("Bearer", doc, null), new List<string>() }
    });

    var basePath = AppContext.BaseDirectory;
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = System.IO.Path.Combine(basePath, xmlFile);
    if (System.IO.File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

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

app.UseSerilogRequestLogging(options =>
{
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("RequestId", httpContext.TraceIdentifier);
        diagnosticContext.Set("User", httpContext.User?.Identity?.Name ?? "anonymous");
        diagnosticContext.Set("RemoteIp", httpContext.Connection.RemoteIpAddress?.ToString());
    };
});

if (builder.Configuration.GetValue<bool>("ReturnExceptions"))
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler(appError =>
    {
        appError.Run(async context =>
        {
            var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
            if (exception == null)
            {
                return;
            }

            var logger = context.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("GlobalExceptionHandler");

            var routeValues = string.Join(", ", context.Request.RouteValues.Select(kvp => $"{kvp.Key}={kvp.Value}"));
            var userName = context.User?.Identity?.Name ?? "anonymous";
            logger.LogInformation(
                "Unhandled exception at {Method} {Path}{Query} (User={User}, RouteValues={RouteValues})",
                context.Request.Method,
                context.Request.Path,
                context.Request.QueryString,
                userName,
                routeValues);

            context.Response.ContentType = "text/plain";

            switch (exception)
            {
                case KvarteretBackend.Application.Exceptions.NotFoundException:
                    logger.LogWarning(exception, "Not found");
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    await context.Response.WriteAsync(exception.Message);
                    return;
                case KvarteretBackend.Application.Exceptions.DuplicateException:
                    logger.LogWarning(exception, "Conflict");
                    context.Response.StatusCode = StatusCodes.Status409Conflict;
                    await context.Response.WriteAsync(exception.Message);
                    return;
                case KvarteretBackend.Application.Exceptions.BusinessRuleException:
                case FormatException:
                    logger.LogWarning(exception, "Bad request");
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    await context.Response.WriteAsync(exception.Message);
                    return;
                default:
                    logger.LogError(exception, "Unhandled exception");
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    await context.Response.WriteAsync("400: Unknown Error.");
                    return;
            }
        });
    });
}

app.UseCors("CorsPolicy");
app.UseResponseCaching(); // Must be called after UseCors
app.UseAuthentication();
app.UseAuthorization();
app.UseSwagger();
app.UseSwaggerUI();

// Populate database with required data
var skipDbInit = string.Equals(
    Environment.GetEnvironmentVariable("SWAGGER_GENERATION"),
    "true",
    StringComparison.OrdinalIgnoreCase);

if (!skipDbInit)
{
    using var scope = app.Services.CreateScope();
    var scopedServices = scope.ServiceProvider;
    DbInitializer.Initialize(
        scopedServices.GetRequiredService<KvarteretDbContext>(),
        scopedServices.GetRequiredService<UserManager<ApplicationUser>>(),
        scopedServices.GetRequiredService<RoleManager<ApplicationRole>>(),
        scopedServices.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer"),
        app.Environment.IsDevelopment()
        ).Wait();
}

var startupLogger = app.Services.GetRequiredService<ILogger<Program>>();
startupLogger.LogInformation("Application starting");
await app.RunAsync();
