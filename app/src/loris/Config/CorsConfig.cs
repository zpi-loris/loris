namespace Loris.Config;

public static class CorsConfig
{
    public const string EnvHostPolicy = nameof(EnvHostPolicy);
    public const string DevPolicy = nameof(DevPolicy);

    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddConfigCors()
        {
            var allowedOrigins =
                builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                ?? ["http://localhost:5173"];

            builder.Services.AddCors(options =>
            {
                options.AddPolicy(
                    name: EnvHostPolicy,
                    policy =>
                    {
                        policy
                            .WithOrigins(allowedOrigins)
                            .AllowAnyHeader()
                            .AllowAnyMethod()
                            .AllowCredentials();
                    }
                );

                options.AddPolicy(
                    name: DevPolicy,
                    policy =>
                    {
                        policy
                            .SetIsOriginAllowed(_ => true)
                            .AllowAnyHeader()
                            .AllowAnyMethod()
                            .AllowCredentials();
                    }
                );
            });

            return builder;
        }
    }
}
