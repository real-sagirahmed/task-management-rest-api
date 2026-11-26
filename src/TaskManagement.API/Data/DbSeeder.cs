using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using TaskManagement.API.Configuration;
using TaskManagement.API.Helpers;
using TaskManagement.API.Models;

namespace TaskManagement.API.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var seedAdmin = scope.ServiceProvider.GetRequiredService<IOptions<SeedAdminOptions>>().Value;
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        foreach (var roleName in RoleNames.All)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join("; ", roleResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to seed role '{roleName}': {errors}");
                }
            }
        }

        if (string.IsNullOrWhiteSpace(seedAdmin.Email) || string.IsNullOrWhiteSpace(seedAdmin.Password))
        {
            return;
        }

        var normalizedEmail = seedAdmin.Email.Trim();
        var adminUser = await userManager.FindByEmailAsync(normalizedEmail);
        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                UserName = normalizedEmail,
                Email = normalizedEmail,
                FullName = string.IsNullOrWhiteSpace(seedAdmin.FullName) ? "System Administrator" : seedAdmin.FullName.Trim(),
                IsActive = true,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(adminUser, seedAdmin.Password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to seed bootstrap Admin user: {errors}");
            }

            logger.LogInformation("Seeded bootstrap Admin account with UserId {UserId}.", adminUser.Id);
        }

        if (!await userManager.IsInRoleAsync(adminUser, RoleNames.Admin))
        {
            var addRoleResult = await userManager.AddToRoleAsync(adminUser, RoleNames.Admin);
            if (!addRoleResult.Succeeded)
            {
                var errors = string.Join("; ", addRoleResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to assign Admin role to bootstrap user: {errors}");
            }
        }
    }
}
