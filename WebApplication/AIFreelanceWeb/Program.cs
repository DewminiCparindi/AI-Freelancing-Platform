using Microsoft.AspNetCore.Authentication.Cookies;
using AIFreelanceWeb.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<DatabaseConnection>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Freelancer/Login";
        options.AccessDeniedPath = "/Home/Index";

        options.Cookie.Name = "AIFreelance.Auth";
        options.Cookie.HttpOnly = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        options.Events.OnRedirectToLogin = context =>
        {
            var requestedPath = context.Request.Path;

            string loginPath;

            if (requestedPath.StartsWithSegments("/Admin"))
            {
                loginPath = "/Admin/Login";
            }
            else if (
                requestedPath.StartsWithSegments("/Client") ||
                requestedPath.StartsWithSegments("/Project"))
            {
                loginPath = "/Client/Login";
            }
            else
            {
                loginPath = "/Freelancer/Login";
            }

            string returnUrl =
                context.Request.PathBase.ToString() +
                context.Request.Path.ToString() +
                context.Request.QueryString.ToString();

            string loginUrl =
                context.Request.PathBase.ToString() +
                loginPath +
                "?ReturnUrl=" +
                Uri.EscapeDataString(returnUrl);

            context.Response.Redirect(loginUrl);

            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
