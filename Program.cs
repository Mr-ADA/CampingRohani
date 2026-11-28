using CampingRohani.Data;
using CampingRohani.Helper;
using CampingRohani.Middleware;
using CampingRohani.Services;
using Microsoft.EntityFrameworkCore;

namespace CampingRohani
{
    public class Program
    {
        public static void Main(string[] args)
        {
            try
            {
                var builder = WebApplication.CreateBuilder(args);

                // Add services to the container.
                builder.Services.AddRazorPages();

                var conn = builder.Configuration.GetConnectionString("DefaultConnection");

                builder.Services.AddDbContext<CampingRohaniContext>(options =>
                    options.UseMySql(conn, ServerVersion.AutoDetect(conn))
                );

                builder.Services.AddScoped<ICounterService, CounterService>();
                builder.Services.AddScoped<ClsCommon>();

                var app = builder.Build();

                // Add error logging middleware
                app.UseMiddleware<ErrorLoggingMiddleware>();

                // Seed database on startup
                using (var scope = app.Services.CreateScope())
                {
                    try
                    {
                        var context = scope.ServiceProvider.GetRequiredService<CampingRohaniContext>();
                        var seeder = new DatabaseSeeder(context);
                        seeder.SeedAsync().Wait();
                        ClsHelper.LogInfo("Database seeding completed successfully");
                    }
                    catch (Exception ex)
                    {
                        ClsHelper.LogError(ex, "Error during database seeding");
                        throw;
                    }
                }

                // Configure the HTTP request pipeline.
                if (!app.Environment.IsDevelopment())
                {
                    app.UseExceptionHandler("/Error");
                    app.UseHsts();
                }

                app.UseHttpsRedirection();
                app.UseStaticFiles();

                app.UseRouting();

                app.UseAuthorization();

                app.MapRazorPages();

                ClsHelper.LogInfo("Application started successfully");

                app.Run();
            }
            catch (Exception ex)
            {
                ClsHelper.LogError(ex, "Critical error during application startup");
                throw;
            }
        }
    }
}
