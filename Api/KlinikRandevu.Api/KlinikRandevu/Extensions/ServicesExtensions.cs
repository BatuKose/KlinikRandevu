
using Entities.Exeptions;
using Entities.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Repositories.Contracts;
using Repositories.EFCore;
using Serilog;
using Services;
using Services.Contracts;
using System.Net.Http;
using System.Text;
using System.Threading.RateLimiting;
using Hangfire;
using KlinikRandevu.Hubs;

namespace KlinikRandevu.Extensions
{
    public static class ServicesExtensions
    {
        public static void ConfigureSqlContext(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<RepositoryContext>(
                options => options.UseSqlServer(configuration.GetConnectionString("sqlConnection"),
                m => m.MigrationsAssembly("KlinikRandevu")
                ));
        }
        public static void ConfigureRepositoryManager(this IServiceCollection services)
        {
            services.AddScoped<IRepositoryManager, RepositoryManager>();
        }
        public static void ConfigureServiceManager(this IServiceCollection services)
        {
            services.AddMemoryCache();
            services.AddScoped<IServiceManager, ServiceManager>();
            services.AddScoped<IUserYetkiService, UserYetkiManager>();
            services.AddScoped<IEmailService, EmailManager>();
            services.AddScoped<ITwilioSmsManager, TwilioSmsManager>(); 
            services.AddScoped<IJobService, JobManger>();
            services.AddHttpClient();
        }

        public static void ConfigureHastaCagri(this IServiceCollection services)
        {
            services.AddSignalR();
            services.AddSingleton<ICagriYayinci, CagriYayinci>();
        }

        public static void MapHastaCagriHub(this WebApplication app)
        {
            app.MapHub<CagriHub>(CagriHub.Yol);
        }

        public static void UseGlobalExceptionMiddleware(this IApplicationBuilder app)
        {
            app.UseMiddleware<GlobalExceptionMiddleware>();
        }
        public static void AddSerilogLogging(this WebApplicationBuilder builder)
        {
            Log.Logger= new LoggerConfiguration().WriteTo.Console()
                .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
                .MinimumLevel.Debug().CreateLogger(); // prod ortamında info'ya geçirilcek
            builder.Host.UseSerilog();
        }
        public static IServiceCollection CorsConfigure(this IServiceCollection services) // prod ortamında kısıtlama getirilcek
        {
            services.AddCors(options=>
            {
                options.AddPolicy("AllowAll", builder =>
                {
                    builder.AllowAnyOrigin()
                    .AllowAnyMethod()
                    .AllowAnyHeader();
                });
            });
            return services;
        }

        public static IServiceCollection ConfigureRateLimiter(this IServiceCollection services)
        {
            //services.AddRateLimiter(options =>
            //{
            //    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            //    options.AddFixedWindowLimiter(policyName: "RateLimit", opt =>
            //    {
            //        var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString()
            //            ?? "unknown";
            //        opt.PermitLimit = 100;
            //        opt.Window = TimeSpan.FromSeconds(30);
            //        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            //        opt.QueueLimit = 3;
            //    });
            //});
            //return services;

            services.AddRateLimiter(options=>
            {
                options.RejectionStatusCode=StatusCodes.Status429TooManyRequests;
                options.AddPolicy("RateLimit", httpContext =>
                {
                    var ipAdress = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: ipAdress,
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit=100,
                            Window=TimeSpan.FromSeconds(30),
                            QueueProcessingOrder=QueueProcessingOrder.OldestFirst,
                            QueueLimit=3
                        }
                        );
                });
            });
            return services;
        }

        public static IServiceCollection ConfigureJWTToken(this IServiceCollection services,IConfiguration configuration)
        {
            var jwtKey = configuration["jwt:Key"];
            if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
                throw new InvalidOperationException(
                    "jwt:Key tanımlı değil ya da 32 karakterden kısa. Anahtarı appsettings.json'a değil user-secrets veya ortam değişkenine (jwt__Key) yazınız.");

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options=>
            {
                options.TokenValidationParameters= new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["jwt:Issuer"],
                    ValidAudience = configuration["jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)
            )
                };
                options.Events = new JwtBearerEvents
                {
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        await YetkiHatasiYaz(context.Response, StatusCodes.Status401Unauthorized,
                            "Oturumunuz bulunamadı ya da süresi doldu, lütfen tekrar giriş yapınız");
                    },
                    OnForbidden = context => YetkiHatasiYaz(context.Response, StatusCodes.Status403Forbidden,
                        "Bu işlem için yetkiniz bulunmamaktadır")
                };
            });

            var personelPolitikasi = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser()
                .RequireRole(Roller.Personel)
                .Build();
            services.AddAuthorization(options =>
            {
                options.AddPolicy(Roller.Personel, personelPolitikasi);
                options.AddPolicy(Roller.Hasta, p => p.RequireAuthenticatedUser().RequireRole(Roller.Hasta));
                options.FallbackPolicy = personelPolitikasi;
            });
            return services;
        }

        private static Task YetkiHatasiYaz(HttpResponse response, int statusCode, string mesaj)
        {
            if (response.HasStarted) return Task.CompletedTask;
            response.StatusCode = statusCode;
            return response.WriteAsJsonAsync(new { IsSuccess = false, Message = mesaj, Data = (object?)null },
                new System.Text.Json.JsonSerializerOptions());
        }
        public static IServiceCollection ConfigureSwagger(this IServiceCollection services)
        {
            services.AddSwaggerGen(c =>
            {
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Bearer {token}"
                });

                c.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
            });

            return services;
        }
        public static IServiceCollection ConfigureHangfire(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddHangfire(config => config
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UseSqlServerStorage(configuration.GetConnectionString("sqlConnection")));

            services.AddHangfireServer();

            return services;
        }
    }
}
