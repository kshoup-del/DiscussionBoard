using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using DiscussionBoard.Data;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Serilog;
using Serilog.Formatting.Compact;
using DiscussionBoard.Authorization;
using Microsoft.AspNetCore.Authorization;
using System.Net;
using Microsoft.AspNetCore.HttpOverrides;


namespace DiscussionBoard
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Get the location of the Logs folder for SeriLog
            string logPath = Path.Combine(builder.Environment.ContentRootPath, "Logs", "discussionboard-.json");

            builder.Configuration["Serilog:WriteTo:1:Args:configure:0:Args:path"] = logPath;

            builder.Services.AddSerilog((services, configuration) => configuration
                .ReadFrom.Configuration(builder.Configuration)
                .ReadFrom.Services(services)
            );

            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ??
                                   throw new InvalidOperationException(
                                       "Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite(connectionString));

            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
                    options.SignIn.RequireConfirmedAccount = !builder.Environment.IsDevelopment())
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            builder.Services.AddRazorPages(options =>
            {
                options.Conventions.AuthorizeFolder("/Forums");
                options.Conventions.AuthorizePage("/Discussion");
                options.Conventions.AuthorizePage("/MyProfile");

                if (builder.Environment.IsEnvironment("Testing"))
                {
                    options.Conventions.AllowAnonymousToPage("/Discussions/Details");
                }
            });

            builder.Services.AddSingleton<ILogReader, JsonLogReader>();
            builder.Services.AddScoped<IApplicationAuthorizationService, ApplicationAuthorizationService>();
            builder.Services.AddScoped<ForumService>();
            builder.Services.AddScoped<DiscussionThreadService>();
            builder.Services.AddScoped<VoteService>();
            builder.Services.AddScoped<PostService>();
            builder.Services.AddScoped<IUserProfileService, UserProfileService>();
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(ApplicationAuthorizationPolicies.IsOwnerOrAdmin, policy =>
                    policy.Requirements.Add(new IsOwnerOrAdminRequirement()));
            });
            string knownProxy = builder.Configuration.GetValue<string?>("KnownProxy") ?? "172.30.50.10";

            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders =
                    ForwardedHeaders.XForwardedFor |
                    ForwardedHeaders.XForwardedProto;

                options.KnownProxies.Add(IPAddress.Parse(knownProxy));
                options.ForwardLimit = 1;
            });

            builder.Services.AddSingleton<IAuthorizationHandler, IsOwnerOrAdminHandler>();
            var app = builder.Build();
            if (args.Contains("--bootstrap-admin", StringComparer.Ordinal))
            {
                if (!app.Environment.IsDevelopment())
                {
                    throw new InvalidOperationException("This tool is development only.");
                }

                await AdminBootstrapper.BootstrapAsync(
                    app.Services,
                    app.Configuration["BootstrapAdmin:Email"]
                );
                return;
            }

            using (var scope = app.Services.CreateScope())
            {
                try
                {
                    var db = scope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();
                    db.Database.Migrate();
                    app.Logger.LogInformation("Database migrations applied");
                }
                catch (Exception ex)
                {
                    app.Logger.LogCritical(ex, "Database migration failed");
                    throw;
                }

                try
                {
                    var roles = scope.ServiceProvider
                        .GetRequiredService<RoleManager<IdentityRole>>();

                    if (app.Environment.IsProduction() &&
                        !roles.RoleExistsAsync(ApplicationRoles.Admin)
                            .GetAwaiter().GetResult())
                    {
                        var result = roles.CreateAsync(
                                new IdentityRole(ApplicationRoles.Admin))
                            .GetAwaiter().GetResult();

                        if (!result.Succeeded)
                            throw new InvalidOperationException(
                                "Unable to create Admin role");
                    }
                }
                catch (Exception ex)
                {
                    app.Logger.LogCritical(ex, "Role initialization failed");
                    throw;
                }

                try
                {
                    var email = app.Configuration["AdminAccount:Email"];
                    var password = app.Configuration["AdminAccount:Password"];

                    if (app.Environment.IsProduction() &&
                        (email is not null || password is not null))
                    {
                        if (string.IsNullOrWhiteSpace(email) ||
                            string.IsNullOrWhiteSpace(password) ||
                            !new System.ComponentModel.DataAnnotations
                                .EmailAddressAttribute().IsValid(email))
                        {
                            throw new InvalidOperationException(
                                "Invalid administrator configuration");
                        }

                        var users = scope.ServiceProvider
                            .GetRequiredService<UserManager<ApplicationUser>>();

                        var admin = users.FindByEmailAsync(email)
                            .GetAwaiter().GetResult();

                        if (admin is null)
                        {
                            admin = new ApplicationUser
                            {
                                UserName = email,
                                Email = email,
                                EmailConfirmed = true
                            };

                            var created = users.CreateAsync(admin, password)
                                .GetAwaiter().GetResult();

                            if (!created.Succeeded)
                                throw new InvalidOperationException(
                                    "Administrator creation failed");

                            var assigned = users.AddToRoleAsync(
                                    admin, ApplicationRoles.Admin)
                                .GetAwaiter().GetResult();

                            if (!assigned.Succeeded)
                            {
                                var removed = users.DeleteAsync(admin)
                                    .GetAwaiter().GetResult();

                                if (!removed.Succeeded)
                                    throw new InvalidOperationException(
                                        "Administrator cleanup failed; seek help");

                                throw new InvalidOperationException(
                                    "Administrator role assignment failed");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    app.Logger.LogCritical(ex, "Administrator seeding failed");
                    throw;
                }
            }


            // Configure the HTTP request pipeline.


            app.UseForwardedHeaders();

            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                // The default HSTS value is 30 days.
                // You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                //app.UseHsts();
            }

            //app.UseHttpsRedirection();

            app.Use(async (context, next) =>
            {
                context.Response.Headers["Content-Security-Policy"]
                    = "default-src 'self';" +
                      "object-src 'none';" +
                      "base-uri 'self';" +
                      "style-src 'self';" +
                      "script-src 'self';" +
                      "form-action 'self'; " +
                      "frame-ancestors 'self';";

                await next();
            });

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapRazorPages()
                .WithStaticAssets();

            app.Run();
        }
    }
}
