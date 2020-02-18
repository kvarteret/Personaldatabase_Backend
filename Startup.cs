using ContosoUniversity.Data;
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Models;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using System.Collections.Generic;

namespace KvarteretBackend
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }


        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            // Add framework services
            services.AddDbContext<KvarteretDbContext>(options =>
            {
                options.UseMySql(Configuration.GetConnectionString("KvarteretConnection"));
            });

            services.AddIdentity<ApplicationUser, ApplicationRole>(config => {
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
                Configuration["Tokens:Issuer"],
                "http://localhost:53149"
            };

            var audiences = new List<string>()
            {
                Configuration["Tokens:Audience"],
                "http://localhost:4200",
            };

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                /*
                
                */
            }).AddJwtBearer(options => {
                options.SaveToken = true;
                options.RequireHttpsMetadata = false;
                options.TokenValidationParameters = new TokenValidationParameters()
                {
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Configuration["Tokens:Key"])),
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
            services.AddCors(options =>
            {
                options.AddPolicy("CorsPolicy",
                    builder => builder.AllowAnyOrigin()
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .AllowCredentials());
            });

            services.Configure<Email>(Configuration.GetSection("Email"));
            services.Configure<Tokens>(Configuration.GetSection("Tokens"));

            var skipSSL = Configuration.GetValue<bool>("LocalTest:skipSSL");
            services.AddMvc(config =>
            {
                if (!skipSSL)
                {
                    config.SslPort = 44372;
                    config.Filters.Add(new RequireHttpsAttribute());
                }
            })
                .AddJsonOptions(options =>
                {
                    options.SerializerSettings.ContractResolver = new CamelCasePropertyNamesContractResolver();
                    options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
                });

            // Add application services.
            services.AddTransient<IEmailSender, MessageSender>();
            services.AddTransient<ISmsSender, MessageSender>();
            services.AddTransient<IUserService, UserService>();

            services.AddAuthorization(options =>
            {
                options.AddPolicy(AuthConstants.Admin, policy => policy.RequireRole(AuthConstants.Admin));
                options.AddPolicy(AuthConstants.Gruppeadmin, policy => policy.RequireRole(AuthConstants.Gruppeadmin, AuthConstants.Admin));
                options.AddPolicy(AuthConstants.Frivillig, policy => policy.RequireRole(AuthConstants.Frivillig, AuthConstants.Gruppeadmin, AuthConstants.Admin));
            });

            services.AddScoped<IAuthorizationHandler, HasGroupAuthorityHandler>();

            services.Configure<FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = 60000000;
                options.BufferBodyLengthLimit = 600000000;
            });
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IHostingEnvironment env, ILoggerFactory loggerFactory, KvarteretDbContext dbContext, UserManager<ApplicationUser> userManager, RoleManager<ApplicationRole> roleManager)
        {
            loggerFactory.AddConsole(Configuration.GetSection("Logging"));
            loggerFactory.AddDebug();

            if (Boolean.Parse(Configuration["ReturnExceptions"]))
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler();
            }


            /*
            app.UseJwtBearerAuthentication(new JwtBearerOptions()
            {
                AutomaticAuthenticate = true,
                AutomaticChallenge = true,
                TokenValidationParameters = new TokenValidationParameters()
                {
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Configuration["Tokens:Key"])),
                    NameClaimType = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier",
                    ValidIssuer = Configuration["Tokens:Issuer"],
                    ValidAudience = Configuration["Tokens:Audience"],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                }
            });
            */

            app.UseCors("CorsPolicy");
            app.UseAuthentication();
            app.UseMvc();

            // Populate database with required data
            DbInitializer.Initialize(dbContext, userManager, roleManager).Wait();
        }
    }
}