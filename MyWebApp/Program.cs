using CareerPath.Data;
using CareerPath.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

// Cloud hosts (Render, Railway, Fly.io, Azure) assign the port via $PORT.
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://*:{port}");
}

// Persist cookie-auth/data-protection keys across restarts when the host
// provides a writable directory (e.g. a Render persistent disk / Azure share).
var dataProtectionKeys = Environment.GetEnvironmentVariable("DATA_PROTECTION_KEYS");
if (!string.IsNullOrWhiteSpace(dataProtectionKeys))
{
    Directory.CreateDirectory(dataProtectionKeys);
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeys))
        .SetApplicationName("CareerPath");
}

builder.Services.AddRazorPages();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login";
        options.AccessDeniedPath = "/Login";
    });

builder.Services.AddAuthorization();

builder.Services.AddSingleton<CareerPathDb>();
builder.Services.AddSingleton<AnnouncementService>();

var app = builder.Build();

// Behind a cloud reverse proxy the original scheme/host arrive via
// X-Forwarded-* headers; honor them before HTTPS redirection/HSTS.
var forwardedOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
forwardedOptions.KnownProxies.Clear();
forwardedOptions.KnownNetworks.Clear();
app.UseForwardedHeaders(forwardedOptions);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

_ = Task.Run(() => DbInitializer.RunAsync(
    app.Configuration.GetConnectionString("CareerPath")!,
    Path.Combine(app.Environment.ContentRootPath, "SQL"),
    app.Logger));

app.Run();
