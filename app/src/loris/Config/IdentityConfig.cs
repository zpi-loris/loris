using Loris.Data;
using Loris.Models;

namespace Loris.Config;

public static class IdentityConfig
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddConfigIdentity()
        {
            services
                .AddIdentityCore<User>(options =>
                {
                    // identity user
                    options.User.RequireUniqueEmail = false;

                    // paswords
                    options.Password.RequiredLength = 8;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireUppercase = true;
                    options.Password.RequireDigit = true;
                    options.Password.RequireNonAlphanumeric = false;

                    // sign-in
                    options.SignIn.RequireConfirmedAccount = false;
                    options.SignIn.RequireConfirmedEmail = false;
                    options.SignIn.RequireConfirmedPhoneNumber = false;
                })
                .AddRoles<UserRole>()
                .AddEntityFrameworkStores<LorisDbContext>();
            return services;
        }
    }
}
