using LibraryManagementEF.Data;
using LibraryManagementEF.Models;
using LibraryManagementEF.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);


// ===============================
// Services
// ===============================

builder.Services.AddControllersWithViews();

// HTTP client used by the optional Open Library book lookup.
builder.Services.AddHttpClient("OpenLibrary", client =>
{
    client.BaseAddress = new Uri("https://openlibrary.org/");
    client.Timeout = TimeSpan.FromSeconds(12);
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        "LibraryManagementEF/1.0");
});


// ===============================
// Database
// ===============================

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));


// ===============================
// Identity
// ===============================

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 8;

})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();



// ===============================
// Google Authentication
// ===============================

builder.Services.AddAuthentication()
    .AddGoogle(options =>
    {
        options.ClientId =
            builder.Configuration["Authentication:Google:ClientId"];

        options.ClientSecret =
            builder.Configuration["Authentication:Google:ClientSecret"];

        options.Scope.Add("profile");
        options.Scope.Add("email");

        options.ClaimActions.MapJsonKey(
            "urn:google:name",
            "name",
            "string");
    });



// ===============================
// Cookie Configuration
// ===============================

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";

    options.AccessDeniedPath = "/Account/Login";

    options.ExpireTimeSpan =
        TimeSpan.FromMinutes(30);

    options.SlidingExpiration = true;

    options.Cookie.IsEssential = true;
});


// ===============================
// Email Service
// ===============================

builder.Services.AddTransient<EmailService>();


// ===============================
// Session
// ===============================

builder.Services.AddSession();


// ===============================
// QuestPDF
// ===============================

QuestPDF.Settings.License =
    QuestPDF.Infrastructure.LicenseType.Community;



var app = builder.Build();


// ===============================
// HTTP Pipeline
// ===============================

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}


app.UseHttpsRedirection();


app.UseStaticFiles();


app.UseRouting();


app.UseSession();


app.UseAuthentication();


app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");


// ===============================
// Seed Identity Roles
// ===============================

using (var scope = app.Services.CreateScope())
{
    var roleManager =
        scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole>>();

    await RoleSeeder.SeedRoles(roleManager);
}

await app.RunAsync();