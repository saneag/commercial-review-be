using Intercon.Application.UsersManagement;
using Intercon.Domain.Entities;
using Intercon.Presentation.Filters;
using Intercon.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using Intercon.Application.Options;
using Intercon.Domain.Enums;
using Intercon.Infrastructure.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Intercon.Presentation.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddAppSettingsOptions(configuration);

        services.AddControllers(options => options.Filters.Add<TimeoutEnforcementFilter>()).AddJsonOptions(opt =>
        {
            // For supporting string to enum conversions
            opt.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });

        services.AddEndpointsApiExplorer();

        services.AddSwaggerConfiguration();

        var allowedOrigins = ProxyConfiguration.AllowedCorsOrigins(configuration);
        if (allowedOrigins.Length > 0)
        {
            services.AddCors(options => options.AddDefaultPolicy(builder => builder
                .WithOrigins(allowedOrigins)
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials()));
        }

        services.AddAppForwardedHeaders(configuration);
        services.AddAppRateLimiting();

        var keysPath = configuration["DataProtection:KeysPath"];
        if (!string.IsNullOrWhiteSpace(keysPath))
        {
            services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysPath));
        }

        services.AddProblemDetails();
        services.AddRouting(options => options.LowercaseUrls = true);

        // Specify identity requirements
        // Must be added before .AddAuthentication otherwise a 404 is thrown on authorized endpoints
        services.AddIdentity<User, IdentityRole<int>>(options =>
            {
                options.SignIn.RequireConfirmedAccount = false;
                options.User.RequireUniqueEmail = true;
                options.Password.RequireDigit = false;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<int>>()
            .AddEntityFrameworkStores<InterconDbContext>()
            .AddTokenProvider<DataProtectorTokenProvider<User>>(TokenOptions.DefaultProvider);

        // These will eventually be moved to a secrets file, but for alpha development appsettings is fine
        var validIssuer = configuration.GetValue<string>("JwtTokenSettings:ValidIssuer");
        var validAudience = configuration.GetValue<string>("JwtTokenSettings:ValidAudience");
        var symmetricSecurityKey = configuration.GetValue<string>("JwtTokenSettings:SymmetricSecurityKey");

        JsonWebTokenHandler.DefaultInboundClaimTypeMap.Clear();

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.SaveToken = true;
            options.IncludeErrorDetails = true;
            options.TokenValidationParameters = new TokenValidationParameters()
            {
                ClockSkew = TimeSpan.Zero,
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ValidIssuer = validIssuer,
                ValidAudience = validAudience,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(symmetricSecurityKey!)
                )
                ,
                RoleClaimType = JwtClaimType.Role
            };
            options.Events = new JwtBearerEvents
            {
                // Browsers send the token as an HttpOnly cookie; the Authorization header still wins.
                // Banned, deleted or re-roled users are rejected so stale tokens stop working at once.
                OnTokenValidated = async context =>
                {
                    var userId = context.Principal?.FindFirstValue(JwtClaimType.UserId);
                    var role = context.Principal?.FindFirstValue(JwtClaimType.Role);

                    if (!int.TryParse(userId, out var id) || !int.TryParse(role, out var roleValue))
                    {
                        context.Fail("Invalid token claims");
                        return;
                    }

                    var db = context.HttpContext.RequestServices.GetRequiredService<InterconDbContext>();
                    var user = await db.Users.AsNoTracking()
                        .Where(u => u.Id == id)
                        .Select(u => new { u.IsBanned, u.Role, u.IsTimedOut, u.TimeoutUntil, u.TimeoutReason })
                        .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

                    if (user is null || user.IsBanned || (int)user.Role != roleValue)
                    {
                        context.Fail("Account is unavailable");
                        return;
                    }

                    if (UserTimeouts.IsActive(user.IsTimedOut, user.TimeoutUntil, DateTime.UtcNow))
                    {
                        context.HttpContext.Items[TimeoutItemKeys.Until] = user.TimeoutUntil;
                        context.HttpContext.Items[TimeoutItemKeys.Reason] = user.TimeoutReason;
                        context.HttpContext.Items[TimeoutItemKeys.Active] = true;
                    }
                },
                OnMessageReceived = context =>
                {
                    if (string.IsNullOrEmpty(context.Token)
                        && context.Request.Cookies.TryGetValue(AuthCookies.AccessToken, out var token))
                    {
                        context.Token = token;
                    }

                    return Task.CompletedTask;
                }
            };
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthPolicies.AtLeastBusinessman, policy => policy.RequireRole(
                ((int)Role.Admin).ToString(), ((int)Role.SuperAdmin).ToString(), ((int)Role.Businessman).ToString()));
            options.AddPolicy(AuthPolicies.CanCreateBusiness, policy => policy.RequireRole(
                ((int)Role.SuperAdmin).ToString(), ((int)Role.Businessman).ToString()));
            options.AddPolicy(AuthPolicies.AdminOrAbove, policy => policy.RequireRole(
                ((int)Role.Admin).ToString(), ((int)Role.SuperAdmin).ToString()));
            options.AddPolicy(AuthPolicies.SuperAdminOnly, policy => policy.RequireRole(
                ((int)Role.SuperAdmin).ToString()));
        });

        return services;
    }

    private static void AddSwaggerConfiguration(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "Intercon API", Version = "v1" });
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                In = ParameterLocation.Header,
                Description = "Please enter a valid token",
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                BearerFormat = "JWT",
                Scheme = "Bearer"
            });

            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        });
    }

    private static void AddAppSettingsOptions(this IServiceCollection services, IConfiguration cfg)
    {
        services.Configure<JwtTokenSettings>(cfg.GetSection(nameof(JwtTokenSettings)));
        services.Configure<EmailSettings>(cfg.GetSection(nameof(EmailSettings)));
        services.Configure<ResetPasswordSettings>(cfg.GetSection(nameof(ResetPasswordSettings)));
        services.Configure<Intercon.Presentation.Options.CorsSettings>(cfg.GetSection("Cors"));
    }
}
