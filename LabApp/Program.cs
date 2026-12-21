using System.Globalization;
using LabApp.Areas.Gravity.Data;
using LabApp.Authorization;
using LabApp.Filters;
using LabApp.Middleware;
using LabApp.Models;
using LabApp.Models.Ef;
using LabApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LabApp;

public class Program
{
    public static async Task Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("pl-PL");
        CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("pl-PL");
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        builder.Services.AddScoped<LogActionFilter>();
        builder.Services.AddSingleton<RequestStats>();
        // Lab 3 + Lab 6 (Zadanie F1)
        builder.Services.AddControllersWithViews(o =>
        {
            o.Filters.Add<GlobalExceptionFilter>();
            o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
        });
        
        //Lab 4
        builder.Services.AddDbContext<AppDbContext>(o =>
            o.UseSqlite(builder.Configuration.GetConnectionString("Default")));
        builder.Services.AddDbContext<GravityContext>(o =>
        {
            o.UseSqlite(builder.Configuration.GetConnectionString("Gravity"));
            if (builder.Configuration.GetValue<bool>("EfLazyLoading"))
            {
                o.UseLazyLoadingProxies();
            }
        });
        
        // Lab 6 – Identity
        builder.Services.AddIdentity<IdentityUser, IdentityRole>(o =>
            {
                o.Password.RequiredLength = 8;
                o.Password.RequireDigit = true;
                o.Password.RequireUppercase = true;
                o.Password.RequireNonAlphanumeric = false;
                o.User.RequireUniqueEmail = true;
                o.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        builder.Services.ConfigureApplicationCookie(o =>
        {
            o.LoginPath = "/Account/Login";
            o.AccessDeniedPath = "/Account/AccessDenied";
            // dla /api zamiast przekierowania zwracamy 401/403 – strony MVC działają jak dotąd
            o.Events.OnRedirectToLogin = ctx => ApiAwareRedirect(ctx.HttpContext, ctx.RedirectUri, StatusCodes.Status401Unauthorized);
            o.Events.OnRedirectToAccessDenied = ctx => ApiAwareRedirect(ctx.HttpContext, ctx.RedirectUri, StatusCodes.Status403Forbidden);
        });
        
        builder.Services.AddSingleton<IAuthorizationHandler, BookOwnerAuthorizationHandler>();

        builder.Services.AddAuthorization(o =>
        {
            o.AddPolicy("AdminOnly",      p => p.RequireRole("Admin"));
            o.AddPolicy("CanDeleteBooks", p => p.RequireClaim("permission", "books.delete"));
            o.AddPolicy("CanEdit",        p => p.RequireRole("Admin", "Editor"));
            o.AddPolicy("GravityWrite",   p => p.RequireRole("Admin", "Editor"));
            o.AddPolicy("BookOwner",      p => p.AddRequirements(new BookOwnerRequirement()));
        });
        
        builder.Services.AddScoped<IBookService, EfBookService>();
        builder.Services.AddScoped<PublisherReportRepository>();
        
        
        var app = builder.Build();
        
        {
            using var scope = app.Services.CreateScope();
            await DbSeeder.InitializeAsync(scope.ServiceProvider);
        }
        
        app.UseStaticFiles();
        app.UseMiddleware<RequestTimingMiddleware>();

        // Configure the HTTP request pipeline.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }

        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage(); // To generuje czytelną stronę błędu
        }
        
        app.UseWhen(
            ctx => !ctx.Request.Path.StartsWithSegments("/api"),
            branch => branch.UseStatusCodePagesWithReExecute("/Home/HttpStatus", "?code={0}"));
        
        app.UseHttpsRedirection();
        // Lab 6 (Zadanie E1) – Content-Security-Policy
        app.Use(async (ctx, next) =>
        {
            ctx.Response.Headers["Content-Security-Policy"] =
                "default-src 'self'; script-src 'self' https://cdnjs.cloudflare.com";
            await next();
        });
        app.UseRouting();
        
        app.UseAuthentication();
        app.UseAuthorization();

        //app.MapStaticAssets();
        
        app.MapControllerRoute("books-by-year", "book/year/{year:int:min(1450)}",
            new { controller = "Book", action = "ByYear" });                    // ograniczenie int + min
        app.MapControllerRoute("books-by-isbn", "book/isbn/{isbn:regex(^\\d{{13}}$)}",
            new { controller = "Book", action = "ByIsbn" });                    // regex: dokładnie 13 cyfr
        app.MapControllerRoute("docs", "docs/{*path}",
            new { controller = "Home", action = "Docs" });                      // catch-all
        app.MapAreaControllerRoute("gravity-area", "Gravity", "Gravity/{controller=Books}/{action=Index}/{id?}");
        app.MapControllerRoute("admin-area", "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
        app.MapControllerRoute("books-archive", "archive/{year:int}/{month:int:range(1,12)}",
            new { controller = "Book", action = "ByYear"});
        app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");   // segmenty opcjonalne

        await app.RunAsync();
    }
    
    private static Task ApiAwareRedirect(HttpContext http, string redirectUri, int apiStatus)
    {
        if (http.Request.Path.StartsWithSegments("/api"))
            http.Response.StatusCode = apiStatus;
        else
            http.Response.Redirect(redirectUri);

        return Task.CompletedTask;
    }
}