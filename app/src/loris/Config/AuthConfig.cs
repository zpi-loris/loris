using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Loris.Auth;
using Loris.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace Loris.Config;

public static class AuthConfig
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddConfigAuth()
        {
            // get IOptions of jwtSettings from configuration
            builder.Services.Configure<JwtSettings>(
                builder.Configuration.GetSection("JwtSettings")
            );
            var jwtSettings =
                builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>()
                ?? throw new ArgumentNullException("JwtSettings environment variables are not set");

            // setup JWT authentication
            builder
                .Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    // disables the old xml claim type URIs
                    options.MapInboundClaims = false;
                    options.IncludeErrorDetails = builder.Environment.IsDevelopment();
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtSettings.Issuer,
                        ValidAudience = jwtSettings.Audience,
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(jwtSettings.Key)
                        ),
                        ClockSkew = TimeSpan.Zero,
                        NameClaimType = JwtRegisteredClaimNames.Name,
                        RoleClaimType = "role",
                    };
                });

            // create all the claims
            builder
                .Services.AddAuthorizationBuilder()
                .AddPolicy(
                    "AdminOnly",
                    policy => policy.RequireAuthenticatedUser().RequireRole(Role.Admin.ToString())
                )
                .AddFallbackPolicy(
                    "AllUsers",
                    policy =>
                        policy
                            .RequireAuthenticatedUser()
                            .RequireRole(Role.Admin.ToString(), Role.Viewer.ToString())
                );

            // make socket requests omit authentication by default
            builder.Services.AddSingleton<
                IAuthorizationHandler,
                SocketPermissiveAuthorizationHandler
            >();

            return builder;
        }
    }
}
