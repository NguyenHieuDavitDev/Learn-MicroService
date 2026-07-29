using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Shared.Auth;

public static class JwtAuthExtensions
{
    public static IServiceCollection AddSharedJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwt = JwtSettings.From(configuration);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret));

        services.AddJwtRevocationStore();

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = "SmartAuth";
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddPolicyScheme("SmartAuth", "JWT or Internal", options =>
            {
                options.ForwardDefaultSelector = context =>
                    context.Request.Headers.ContainsKey("X-Internal-Service-Key")
                        ? InternalServiceAuthHandler.SchemeName
                        : JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = key,
                    ClockSkew = TimeSpan.FromMinutes(1),
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var jti = context.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                        if (string.IsNullOrEmpty(jti)) return;

                        var store = context.HttpContext.RequestServices.GetService<IJwtRevocationStore>();
                        if (store is null) return;

                        if (await store.IsRevokedAsync(jti, context.HttpContext.RequestAborted))
                            context.Fail("Token đã bị thu hồi");
                    },
                };
            })
            .AddScheme<AuthenticationSchemeOptions, InternalServiceAuthHandler>(
                InternalServiceAuthHandler.SchemeName, null);

        services.AddAuthorization();
        services.AddTransient<InternalServiceKeyHandler>();
        return services;
    }
}
