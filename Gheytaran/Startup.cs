using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Gheytaran.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc;
using Helpers;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Identity.UI.Services;
using reCAPTCHA.AspNetCore;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.AspNetCore.Http;
using WebMarkupMin.AspNetCore3;
using Jobs;
using Quartz.Impl;
using Quartz;
using Quartz.Spi;
using ZarinPalDriver;

namespace Gheytaran
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddHttpClient();

            services.AddSingleton<IJobFactory, SingletonJobFactory>();
            services.AddSingleton<ISchedulerFactory, StdSchedulerFactory>();
            services.AddSingleton<KeepAliveJob>();
            services.AddSingleton(new JobSchedule(jobType: typeof(KeepAliveJob), cronExpression: "0 */3 * ? * *"));
            services.AddHostedService<QuartzHostedService>();

            services.Configure<CookieTempDataProviderOptions>(options =>
            {
                options.Cookie.IsEssential = true;
            });

            services.AddDbContext<ApplicationDbContext>(options => options.UseLazyLoadingProxies().UseSqlServer(Configuration.GetConnectionString("DefaultConnection")));

            services.AddIdentity<ApplicationUser, IdentityRole>(options => {
                options.Password.RequiredLength = 6;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = false;
                options.User.AllowedUserNameCharacters = "0123456789";
                options.SignIn.RequireConfirmedAccount = false;
                options.SignIn.RequireConfirmedEmail = false;
                options.SignIn.RequireConfirmedPhoneNumber = true;
                options.Tokens.PasswordResetTokenProvider = TokenOptions.DefaultPhoneProvider;
            }).AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();

            services.AddRouting(option =>
            {
                option.ConstraintMap["slugify"] = typeof(SlugifyParameterTransformer);
                option.LowercaseUrls = true;
            });

            services.AddControllersWithViews();
            services.AddRazorPages();

            services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = $"/Profile/Login";
                options.LogoutPath = $"/Profile/Logout";
                options.AccessDeniedPath = $"/Profile/AccessDenied";
            });

            services.AddSession();
            services.AddSingleton(HtmlEncoder.Create(allowedRanges: new[] { UnicodeRanges.BasicLatin, UnicodeRanges.Arabic }));

            services.AddSingleton<ILinkTools, LinkTools>();
            services.AddRecaptcha(Configuration.GetSection("RecaptchaSettings"));

            services.AddScoped<SMSSender>();
            services.AddScoped<IEmailSender, EmailSender>();
            services.AddWebMarkupMin().AddHtmlMinification(a => { a.MinificationSettings.RemoveHtmlComments = true; a.MinificationSettings.MinifyEmbeddedJsCode = true; });
            services.AddZarinPalDriver();
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            //if (env.IsDevelopment())
            //{
            //    app.UseDeveloperExceptionPage();
            //    app.UseDatabaseErrorPage();
            //}
            //else
            //{
            //    app.UseExceptionHandler("/Home/Error");
            //    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            //    app.UseHsts();
            //}

            app.UseDeveloperExceptionPage();
            app.UseDatabaseErrorPage();

            app.UseStatusCodePages();
            app.UseRewriter(new RewriteOptions().Add(new RedirectLowerCaseRule()));
            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseSession();
            app.Use(async (context, next) =>
            {
                if (context.Session != null)
                {
                    var u = context.User;
                    if (u.Identity.IsAuthenticated)
                    {
                        string userName = context.User.Identity.Name;
                        if (context.Session.GetString("Name") == null || context.Session.GetString("Avatar") == null)
                        {
                            using var db = new ApplicationDbContext();
                            var x = await db.ApplicationUser.AsNoTracking().SingleOrDefaultAsync(a => a.UserName.Equals(userName));
                            context.Session.SetString("Name", $"{x.Firstname} {x.Lastname}");
                            context.Session.SetString("Avatar", string.IsNullOrEmpty(x.Avatar) ? "" : x.Avatar);
                        }
                    }
                    else
                    {
                        if (context.Session.Get("Name") != null)
                            context.Session.Remove("Name");

                        if (context.Session.Get("Avatar") != null)
                            context.Session.Remove("Avatar");
                    }
                }
                await next.Invoke();
            });

            app.UseWebMarkupMin();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller:slugify}/{action:slugify}/{id?}",
                    defaults: new { controller = "Home", action = "Index" });
                endpoints.MapRazorPages();
            });
        }
    }
}
