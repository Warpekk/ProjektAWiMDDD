
using Microsoft.AspNetCore.Identity;
using ProjektAWiMDDD.Models;

namespace ProjektAWiMDDD.Data
{
    public static class AdminSeeder
    {
        public static async Task CreateAdminAsync(
            UserManager<User> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            const string email = "admin@app.com";
            const string username = "admin@app.com";
            const string password = "Admin123.";

            if (!await roleManager.RoleExistsAsync("Admin"))
            {
                await roleManager.CreateAsync(new IdentityRole("Admin"));
            }

            var user = await userManager.FindByEmailAsync(email);

            if (user == null)
            {
                user = new User
                {
                    UserName = username,
                    Email = email,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(user, password);

                if (!createResult.Succeeded)
                {
                    throw new Exception(string.Join(
                        ", ",
                        createResult.Errors.Select(e => e.Description)
                    ));
                }
            }

            if (!await userManager.IsInRoleAsync(user, "Admin"))
            {
                var roleResult = await userManager.AddToRoleAsync(user, "Admin");

                if (!roleResult.Succeeded)
                {
                    throw new Exception(string.Join(
                        ", ",
                        roleResult.Errors.Select(e => e.Description)
                    ));
                }
            }
        }
    }
}
