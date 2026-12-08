using System.Globalization;
using LabApp.Areas.Gravity.Data;
using LabApp.Filters;
using LabApp.Middleware;
using LabApp.Models;
using LabApp.Models.Ef;
using LabApp.Services;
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
        //Lab 3
        builder.Services.AddControllersWithViews(o => o.Filters.Add<GlobalExceptionFilter>());
        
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
        
        
        builder.Services.AddScoped<IBookService, EfBookService>();
        builder.Services.AddScoped<PublisherReportRepository>();
        
        
        var app = builder.Build();
        
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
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
        
        app.UseStatusCodePagesWithReExecute("/Home/HttpStatus", "?code={0}");
        
        app.UseHttpsRedirection();
        app.UseRouting();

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
}