using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Loris.Json;

namespace Loris.Config;

public static class ControllersConfig
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddConfigControllers()
        {
            services
                .AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.Converters.Add(
                        new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
                    );
                    options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
                    options.JsonSerializerOptions.TypeInfoResolver = new DefaultJsonTypeInfoResolver
                    {
                        Modifiers = { OneOfTypesPropertyModifier.Modifier },
                    };
                });

            return services;
        }
    }
}
