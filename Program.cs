
//using KolevMetal.Models;
//using KolevMetal.Data;
//using Microsoft.AspNetCore.Identity;
//using Microsoft.EntityFrameworkCore;
//using KolevMetal.Services;
//using KolevMetal.Entities;

//var builder = WebApplication.CreateBuilder(args);

//// Database configuration
//var connectionString = builder.Configuration
//    .GetConnectionString("DefaultConnection")
//    ?? throw new InvalidOperationException(
//        "Connection string 'DefaultConnection' not found.");

//builder.Services.AddDbContext<ApplicationDbContext>(options =>
//    options.UseSqlServer(connectionString));

//builder.Services.AddDatabaseDeveloperPageExceptionFilter();

//// Identity configuration
//builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
//    options.SignIn.RequireConfirmedAccount = false)
//    .AddRoles<IdentityRole>()
//    .AddEntityFrameworkStores<ApplicationDbContext>();

//builder.Services.Configure<SecurityStampValidatorOptions>(
//    options =>
//    {
//        options.ValidationInterval = TimeSpan.Zero;
//    });

//builder.Services.AddControllersWithViews();

//builder.Services.AddHttpContextAccessor();

//builder.Services.AddScoped<CartService>();

//// Email configuration
//builder.Services.Configure<EmailSettings>(
//    builder.Configuration.GetSection("EmailSettings"));

//builder.Services.AddScoped<IEmailService, EmailService>();

//builder.Services.AddDistributedMemoryCache();

//// Session configuration
//builder.Services.AddSession(options =>
//{
//    options.IdleTimeout = TimeSpan.FromMinutes(60);

//    options.Cookie.HttpOnly = true;

//    options.Cookie.IsEssential = true;
//});

//var app = builder.Build();

//// Seed roles and administrator
//using (var scope = app.Services.CreateScope())
//{
//    var services = scope.ServiceProvider;

//    await DbSeeder.SeedRolesAsync(services);

//    await DbSeeder.SeedAdminAsync(
//        services,
//        app.Configuration);
//}

//// HTTP request pipeline
//if (app.Environment.IsDevelopment())
//{
//    app.UseMigrationsEndPoint();
//}
//else
//{
//    app.UseExceptionHandler("/Home/Error");

//    app.UseHsts();
//}

//app.UseHttpsRedirection();

//app.UseStaticFiles();

//app.UseRouting();

//app.UseSession();

//app.UseAuthentication();

//// Restrict administrators to the admin area
//app.Use(async (context, next) =>
//{
//    if (context.User.Identity?.IsAuthenticated == true &&
//        context.User.IsInRole("Admin"))
//    {
//        var area = context.Request.RouteValues["area"]?.ToString();
//        var page = context.Request.RouteValues["page"]?.ToString();

//        var isAdminArea = string.Equals(
//            area,
//            "Admin",
//            StringComparison.OrdinalIgnoreCase);

//        var isLogout =
//            string.Equals(area, "Identity",
//                StringComparison.OrdinalIgnoreCase) &&
//            string.Equals(page, "/Account/Logout",
//                StringComparison.OrdinalIgnoreCase) &&
//            HttpMethods.IsPost(context.Request.Method);

//        var isErrorPage =
//            string.Equals(
//                context.Request.RouteValues["controller"]?.ToString(),
//                "Home",
//                StringComparison.OrdinalIgnoreCase) &&
//            string.Equals(
//                context.Request.RouteValues["action"]?.ToString(),
//                "Error",
//                StringComparison.OrdinalIgnoreCase);

//        var endpoint = context.GetEndpoint();

//        var isApplicationPage =
//            context.Request.RouteValues.ContainsKey("controller") ||
//            context.Request.RouteValues.ContainsKey("page");

//        if (endpoint != null &&
//            isApplicationPage &&
//            !isAdminArea &&
//            !isLogout &&
//            !isErrorPage)
//        {
//            if (HttpMethods.IsGet(context.Request.Method) ||
//                HttpMethods.IsHead(context.Request.Method))
//            {
//                context.Response.Redirect(
//                    $"{context.Request.PathBase}/Admin/Dashboard");
//            }
//            else
//            {
//                context.Response.StatusCode =
//                    StatusCodes.Status403Forbidden;
//            }

//            return;
//        }
//    }

//    await next();
//});

//app.UseAuthorization();

//app.MapStaticAssets();

//// Administration routing
//app.MapAreaControllerRoute(
//    name: "admin",
//    areaName: "Admin",
//    pattern: "Admin/{controller=Dashboard}/{action=Index}/{id?}")
//    .WithStaticAssets();

//// Public website routing
//app.MapControllerRoute(
//    name: "default",
//    pattern: "{controller=Home}/{action=Index}/{id?}")
//    .WithStaticAssets();

//app.MapRazorPages()
//    .WithStaticAssets();

//app.Run();




using KolevMetal.Models;
using KolevMetal.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using KolevMetal.Services;
using KolevMetal.Entities;

var builder = WebApplication.CreateBuilder(args);

// Database configuration
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity configuration
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.Configure<SecurityStampValidatorOptions>(
    options =>
    {
        options.ValidationInterval = TimeSpan.Zero;
    });

builder.Services.AddControllersWithViews();

builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<CartService>();

// Email configuration
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));

builder.Services.AddScoped<IEmailService, EmailService>();

builder.Services.AddDistributedMemoryCache();

// Session configuration
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);

    options.Cookie.HttpOnly = true;

    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// Seed roles and administrator
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    await DbSeeder.SeedRolesAsync(services);

    await DbSeeder.SeedAdminAsync(
        services,
        app.Configuration);
}

// HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

// Custom error pages
app.UseStatusCodePagesWithReExecute(
    "/Home/StatusCodePage", "?code={0}");

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthentication();

// Restrict administrators to the admin area
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true &&
        context.User.IsInRole("Admin"))
    {
        var area = context.Request.RouteValues["area"]?.ToString();
        var page = context.Request.RouteValues["page"]?.ToString();

        var isAdminArea = string.Equals(
            area,
            "Admin",
            StringComparison.OrdinalIgnoreCase);

        var isLogout =
            string.Equals(area, "Identity",
                StringComparison.OrdinalIgnoreCase) &&
            string.Equals(page, "/Account/Logout",
                StringComparison.OrdinalIgnoreCase) &&
            HttpMethods.IsPost(context.Request.Method);

        var controller =
            context.Request.RouteValues["controller"]?.ToString();

        var action =
            context.Request.RouteValues["action"]?.ToString();

        var isErrorPage =
            string.Equals(
                controller,
                "Home",
                StringComparison.OrdinalIgnoreCase) &&
            (
                string.Equals(
                    action,
                    "Error",
                    StringComparison.OrdinalIgnoreCase) ||

                string.Equals(
                    action,
                    "StatusCodePage",
                    StringComparison.OrdinalIgnoreCase)
            );

        var endpoint = context.GetEndpoint();

        var isApplicationPage =
            context.Request.RouteValues.ContainsKey("controller") ||
            context.Request.RouteValues.ContainsKey("page");

        if (endpoint != null &&
            isApplicationPage &&
            !isAdminArea &&
            !isLogout &&
            !isErrorPage)
        {
            if (HttpMethods.IsGet(context.Request.Method) ||
                HttpMethods.IsHead(context.Request.Method))
            {
                context.Response.Redirect(
                    $"{context.Request.PathBase}/Admin/Dashboard");
            }
            else
            {
                context.Response.StatusCode =
                    StatusCodes.Status403Forbidden;
            }

            return;
        }
    }

    await next();
});

app.UseAuthorization();

app.MapStaticAssets();

// Administration routing
app.MapAreaControllerRoute(
    name: "admin",
    areaName: "Admin",
    pattern: "Admin/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

// Public website routing
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
    .WithStaticAssets();

app.Run();
