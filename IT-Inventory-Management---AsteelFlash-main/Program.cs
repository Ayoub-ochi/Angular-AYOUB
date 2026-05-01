using ITStockM.Components;
using ITStockM.Services;
using ITStockM.Services.InventoryIntelligence;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;
using Radzen;
using System.Globalization;

QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents().AddHubOptions(options => options.MaximumReceiveMessageSize = 10 * 1024 * 1024);
builder.Services.AddControllers();
builder.Services.AddRadzenComponents();

builder.Services.AddHttpClient();
builder.Services.AddScoped<ITStockM.ITStockManagmentService>();
builder.Services.AddScoped<InventoryIntelligenceDataService>();
builder.Services.AddSingleton<InventoryIntelligencePdfService>();
builder.Services.AddDbContext<ITStockM.Data.ITStockManagmentContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("ITStockManagmentConnection"));
});
builder.Services.AddRazorPages(); 
builder.Services.AddServerSideBlazor(); 
builder.Services.AddLocalization();

builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthenticationStateProvider>();
builder.Services.AddScoped<CustomAuthenticationStateProvider>(); 
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "IT";
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/access-denied";
       
        options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
        
        

    });

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});
builder.Services.AddAuthorization();
builder.Services.AddSingleton<EmployeeRoleResolver>();
{
    var smtp = builder.Configuration.GetSection("Smtp");
    var host = smtp["Host"] ?? "smtp.gmail.com";
    var port = int.TryParse(smtp["Port"], out var p) ? p : 587;
    var user = (smtp["User"] ?? smtp["From"] ?? string.Empty).Trim();
    var password = smtp["Password"] ?? string.Empty;
    builder.Services.AddSingleton(new EmailService(host, port, user, password));
}
builder.Services.AddScoped<NewOfferEmailNotifier>();
builder.Services.AddScoped<NewRequestEmailNotifier>();
builder.Services.AddScoped<OfferAcceptedEmailNotifier>();
builder.Services.AddScoped<CriticalStockEmailNotifier>();
builder.Services.AddHostedService<EmailBackgroundService>();

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
var supportedCultures = new[] { new CultureInfo("fr-FR") };
var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("fr-FR"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
};
app.UseRequestLocalization(localizationOptions);
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapControllers();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();