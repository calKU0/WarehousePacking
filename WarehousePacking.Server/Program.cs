using Blazored.LocalStorage;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;
using WarehousePacking.Server;
using WarehousePacking.Server.Services;
using WarehousePacking.Server.Settings;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddCircuitOptions(options =>
    {
        options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromSeconds(5);
        options.JSInteropDefaultCallTimeout = TimeSpan.FromSeconds(10);
        options.DetailedErrors = true;
    });

builder.Services.AddBlazoredLocalStorage();

// Login lives in an encrypted HttpOnly cookie, so a protected page is refused on
// the very first HTTP request, before any of it reaches the browser.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "WarehousePacking.Auth";
        options.LoginPath = "/login";
        options.ReturnUrlParameter = "returnUrl";
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddSingleton<LoginTicketService>();

// Settings
builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("AppSettings"));
builder.Services.Configure<ApiSettings>(builder.Configuration.GetSection("Apis"));
builder.Services.Configure<CrystalReportsOptions>(builder.Configuration.GetSection("CrystalReports"));
builder.Services.Configure<InPostSettings>(builder.Configuration.GetSection("InPost"));
// Identity (station + operator) attached to every API call, scoped per circuit.
builder.Services.AddScoped<ClientContext>();

// Database client
builder.Services.AddHttpClient("Database", (serviceProvider, client) =>
{
    var settings = serviceProvider.GetRequiredService<IOptions<ApiSettings>>().Value;
    client.BaseAddress = new Uri(settings.Database.BaseUrl);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    client.DefaultRequestHeaders.Add("X-Api-Key", settings.Database.ApiKey);
    client.Timeout = TimeSpan.FromSeconds(200);
});

// Scopes
builder.Services.AddScoped<PrintAgentStatusService>();
builder.Services.AddScoped<PrintServiceClient>();
builder.Services.AddScoped<ClientPrinterService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<WorkstationService>();
builder.Services.AddScoped<PackingService>();
builder.Services.AddScoped<UserSessionService>();
builder.Services.AddScoped<ShipmentService>();
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddSingleton<PackingCollaborationService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// TEMP: see the matching note in WarehousePacking.API/Program.cs.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.MapStaticAssets();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapAuthEndpoints();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();