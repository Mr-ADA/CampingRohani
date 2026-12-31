using CampingRohani.Data;
using CampingRohani.Helper;
using CampingRohani.Middleware;
using CampingRohani.Model;
using CampingRohani.Services;
using Microsoft.AspNetCore.Identity;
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
                // Staff area: everything under /Admin needs a staff login (participants never log in).
                builder.Services.AddRazorPages(options =>
                {
                    options.Conventions.AuthorizeFolder("/Admin", AppPolicies.Staff);
                    options.Conventions.AuthorizeFolder("/Admin/Payments", AppPolicies.Admin);
                    options.Conventions.AuthorizePage("/Admin/Logs", AppPolicies.Admin);
                    options.Conventions.AllowAnonymousToPage("/Admin/Login");
                    options.Conventions.AllowAnonymousToPage("/Admin/AccessDenied");
                });

                var conn = builder.Configuration.GetConnectionString("DefaultConnection");

                builder.Services.AddDbContext<CampingRohaniContext>(options =>
                    options.UseMySql(conn, ServerVersion.AutoDetect(conn))
                );

                // ===== Staff accounts (ASP.NET Core Identity) =====
                builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
                    {
                        options.User.RequireUniqueEmail = true;
                        options.SignIn.RequireConfirmedAccount = false;

                        options.Password.RequiredLength = 10;
                        options.Password.RequireDigit = true;
                        options.Password.RequireLowercase = false;
                        options.Password.RequireUppercase = false;
                        options.Password.RequireNonAlphanumeric = false;

                        // 5 wrong passwords lock the account for 15 minutes.
                        options.Lockout.AllowedForNewUsers = true;
                        options.Lockout.MaxFailedAccessAttempts = 5;
                        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                    })
                    .AddEntityFrameworkStores<CampingRohaniContext>()
                    .AddDefaultTokenProviders()
                    .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>();

                builder.Services.ConfigureApplicationCookie(options =>
                {
                    options.Cookie.Name = "CampRohani.Staff";
                    options.Cookie.HttpOnly = true;
                    // HTTPS-only cookie outside Development (local http profile still works).
                    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
                        ? CookieSecurePolicy.SameAsRequest
                        : CookieSecurePolicy.Always;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.LoginPath = "/admin/login";
                    options.LogoutPath = "/admin/logout";
                    options.AccessDeniedPath = "/admin/access-denied";
                    // Signed out after 30 minutes without activity.
                    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                    options.SlidingExpiration = true;
                });

                builder.Services.AddAuthorization(options =>
                {
                    options.AddPolicy(AppPolicies.Staff, policy => policy.RequireRole(AppRoles.All));
                    options.AddPolicy(AppPolicies.Admin, policy =>
                        policy.RequireRole(AppRoles.SuperAdmin, AppRoles.Master, AppRoles.Admin));
                });

                builder.Services.AddScoped<IdentitySeeder>();
                builder.Services.AddScoped<IPaymentReviewService, PaymentReviewService>();
                builder.Services.AddScoped<ICounterService, CounterService>();
                builder.Services.AddScoped<ClsCommon>();

                // Payment page access: only the browser that registered or passed Cek Pendaftaran.
                builder.Services.AddHttpContextAccessor();
                builder.Services.AddScoped<IRegistrationAccess, RegistrationAccess>();
                builder.Services.AddPublicFormRateLimit();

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

                        // Staff roles, default venue, seed accounts (test admin only in Development).
                        // Needs the AddAdminIdentity migration applied first (Update-Database).
                        scope.ServiceProvider.GetRequiredService<IdentitySeeder>()
                            .SeedAsync().GetAwaiter().GetResult();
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
                app.UseRateLimiter();

                app.UseAuthentication();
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
