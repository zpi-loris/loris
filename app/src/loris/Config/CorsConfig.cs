namespace Loris.Config;

public static class CorsConfig
{
    public const string LocalhostFrontendPolicy = "LocalhostFrontendPolicy";
    public const string DevPolicy = "DevPolicy";

    extension(IServiceCollection services)
    {
        public IServiceCollection AddConfigCors()
        {
            services.AddCors(options =>
            {
                options.AddPolicy(
                    name: LocalhostFrontendPolicy,
                    policy =>
                    {
                        policy
                            .WithOrigins("http://localhost:5173")
                            .AllowAnyHeader()
                            .AllowAnyMethod();
                    }
                );
                options.AddPolicy(
                    name: DevPolicy,
                    policy =>
                    {
                        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
                    }
                );
            });
            return services;
        }
    }
}
