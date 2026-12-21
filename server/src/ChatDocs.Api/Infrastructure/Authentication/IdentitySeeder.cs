using ChatDocs.Api.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace ChatDocs.Api.Infrastructure.Authentication
{
    public class IdentitySeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<
                RoleManager<IdentityRole<Guid>>>();

            string[] roles = ["Admin", "Employee"];

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(
                        new IdentityRole<Guid>(role));
                }
            }

            var userManager = services.GetRequiredService<
                UserManager<AppUser>>();

            var adminEmail = services
                .GetRequiredService<IConfiguration>()["SeedAdmin:Email"];

            var adminPassword = services
                .GetRequiredService<IConfiguration>()["SeedAdmin:Password"];

            if (string.IsNullOrWhiteSpace(adminEmail) ||
                string.IsNullOrWhiteSpace(adminPassword))
            {
                return;
            }

            var admin = await userManager.FindByEmailAsync(adminEmail);

            if (admin is null)
            {
                admin = new AppUser
                {
                    UserName = "Admin01",
                    Email = adminEmail,
                    EmailConfirmed = true,
                    IsActive = true
                };

                var result = await userManager.CreateAsync(
                    admin, adminPassword);

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        string.Join("; ", result.Errors.Select(e => e.Description)));
                }
            }

            if (!await userManager.IsInRoleAsync(admin, "Admin"))
            {
                await userManager.AddToRoleAsync(admin, "Admin");
            }
        }
    }
}