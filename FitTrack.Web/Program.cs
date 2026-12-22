using FitTrack.Web.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FitTrack.Web.Repositories;
using FitTrack.Web.Hubs;

namespace FitTrack.Web
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));
            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
                options.SignIn.RequireConfirmedAccount = false)
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();
            builder.Services.AddControllersWithViews();
            builder.Services.AddSignalR();

            builder.Services.AddScoped<IExerciseRepository, ExerciseRepository>();
            builder.Services.AddScoped<IWorkoutPlanRepository, WorkoutPlanRepository>();
            builder.Services.AddScoped<IWorkoutLogRepository, WorkoutLogRepository>();
            builder.Services.AddScoped<IAdminStatisticsRepository, AdminStatisticsRepository>();
            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                var roleManager = scope.ServiceProvider
                    .GetRequiredService<RoleManager<IdentityRole>>();

                var userManager = scope.ServiceProvider
                    .GetRequiredService<UserManager<ApplicationUser>>();

                string[] roles = { "Admin", "User" };

                foreach (var role in roles)
                {
                    if (!await roleManager.RoleExistsAsync(role))
                    {
                        var result = await roleManager.CreateAsync(new IdentityRole(role));

                        if (!result.Succeeded)
                        {
                            throw new Exception("Failed to create role: " + role);
                        }
                    }
                }

                var adminUser = await userManager.FindByEmailAsync("admin123@gmail.com");

                if (adminUser != null)
                {
                    if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
                    {
                        var result = await userManager.AddToRoleAsync(adminUser, "Admin");

                        if (!result.Succeeded)
                        {
                            throw new Exception("Failed to assign Admin role.");
                        }
                    }

                    if (!await userManager.IsInRoleAsync(adminUser, "User"))
                    {
                        var result = await userManager.AddToRoleAsync(adminUser, "User");

                        if (!result.Succeeded)
                        {
                            throw new Exception("Failed to assign User role.");
                        }
                    }
                }
                else
                {
                    app.Logger.LogWarning("Admin account admin123@gmail.com was not found.");
                }
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapHub<WorkoutHub>("/hubs/workout");
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();
            app.MapRazorPages()
               .WithStaticAssets();

            app.Run();
        }
    }
}
