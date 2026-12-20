using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LabApp.Models.Ef;

public static class DbSeeder
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var config = services.GetRequiredService<IConfiguration>();

        await db.Database.MigrateAsync();

        // Admin
        if (!await roles.RoleExistsAsync("Admin"))
            await roles.CreateAsync(new IdentityRole("Admin"));

        var admin = await users.FindByEmailAsync("admin@bookstore.local");
        if (admin is null)
        {
            var password = config["Seed:AdminPassword"];
            if (string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException(
                    "Brak hasła 'Seed:AdminPassword' w konfiguracji / User Secrets.");

            admin = new IdentityUser
            {
                UserName = "admin@bookstore.local",
                Email = "admin@bookstore.local",
                EmailConfirmed = true
            };

            var createResult = await users.CreateAsync(admin, password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Nie udało się utworzyć konta Admin: {errors}");
            }
        }

        if (!await users.IsInRoleAsync(admin, "Admin"))
            await users.AddToRoleAsync(admin, "Admin");

        var claims = await users.GetClaimsAsync(admin);
        if (!claims.Any(c => c.Type == "permission" && c.Value == "books.delete"))
            await users.AddClaimAsync(admin, new Claim("permission", "books.delete"));
        
        // Edytor
        if (!await roles.RoleExistsAsync("Editor"))
            await roles.CreateAsync(new IdentityRole("Editor"));

        var editor = await users.FindByEmailAsync("editor@bookstore.local");
        if (editor is null)
        {
            var editorPassword = config["Seed:EditorPassword"] ?? config["Seed:AdminPassword"];
            if (!string.IsNullOrWhiteSpace(editorPassword))
            {
                editor = new IdentityUser
                {
                    UserName = "editor@bookstore.local",
                    Email = "editor@bookstore.local",
                    EmailConfirmed = true
                };
                var res = await users.CreateAsync(editor, editorPassword);
                if (!res.Succeeded)
                    throw new InvalidOperationException(string.Join("; ", res.Errors.Select(e => e.Description)));
            }
        }

        if (editor is not null && !await users.IsInRoleAsync(editor, "Editor"))
            await users.AddToRoleAsync(editor, "Editor");
    }
}