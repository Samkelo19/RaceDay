
namespace RaceDay.MVC
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add MVC controllers and views
            builder.Services.AddControllersWithViews();

            // Enable cookie authentication for MVC users
            builder.Services.AddAuthentication("RaceDayCookie")
                .AddCookie("RaceDayCookie", options =>
                {
                    options.LoginPath = "/Account/Login";
                    options.AccessDeniedPath = "/Account/AccessDenied";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                });

            // Enable session storage
            builder.Services.AddDistributedMemoryCache();

            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            });


            builder.Services.AddHttpClient("RaceDayAPI", client =>
            {
                var apiUrl = builder.Configuration["RaceDayApi:BaseUrl"]
                    ?? throw new InvalidOperationException(
                        "RaceDayApi:BaseUrl is not configured.");

                client.BaseAddress = new Uri(apiUrl);
            })
            .ConfigurePrimaryHttpMessageHandler(() =>
                new HttpClientHandler
                {
                    UseCookies = false,
                    AllowAutoRedirect = false
                });


            var app = builder.Build();

            // Configure error handling
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();

            app.UseRouting();

            // Enable session middleware
            app.UseSession();

            app.UseAuthentication();
            app.UseAuthorization();

            // Serve static files
            app.MapStaticAssets();

            // Set the default MVC page
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
