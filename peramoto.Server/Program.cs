using Microsoft.EntityFrameworkCore;
using peramoto.Server.BetterGov;
using peramoto.Server.Data;
using peramoto.Server.Data.Repositories;
using peramoto.Server.Domain.Bicam;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddDbContext<PeramotoDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Peramoto")
        ?? throw new InvalidOperationException("Connection string 'Peramoto' is not configured.")));
builder.Services.AddHttpClient<BicamDataService>(client =>
{
    client.BaseAddress = new Uri("https://budget.bettergov.ph/api/v1/");
    client.Timeout = TimeSpan.FromSeconds(30);
    client.MaxResponseContentBufferSize = 32 * 1024 * 1024;
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Peramoto/0.1 (+https://github.com/apangilinan23/peramoto)");
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<BicamImportService>();
builder.Services.AddSingleton<BicamSyncQueue>();
builder.Services.AddSingleton<IBicamSyncRequest>(sp => sp.GetRequiredService<BicamSyncQueue>());
builder.Services.AddScoped<IBicamUnitOfWork, BicamUnitOfWork>();
builder.Services.AddScoped<IBicamSnapshotService, BicamSnapshotService>();
builder.Services.AddScoped<IBicamProjectService, BicamProjectService>();
builder.Services.AddScoped<IBicamMapService, BicamMapService>();
builder.Services.AddScoped<IBicamGazetteerService, BicamGazetteerService>();
builder.Services.AddHostedService<BicamSyncWorker>();
builder.Services.AddSingleton<ILocalGazetteer>(sp => new LocalGazetteer(sp.GetRequiredService<IWebHostEnvironment>()));
var geocodingEnabled = builder.Configuration.GetValue<bool>("Geocoding:Enabled") &&
    string.Equals(builder.Configuration["Geocoding:Provider"], "Nominatim", StringComparison.OrdinalIgnoreCase);
if (geocodingEnabled)
{
    var geocodingBaseAddress = NominatimClient.ValidateBaseAddress(builder.Configuration["Geocoding:BaseUrl"]);
    builder.Services.AddHttpClient<NominatimClient>(client =>
    {
        client.BaseAddress = geocodingBaseAddress;
        client.Timeout = TimeSpan.FromSeconds(30);
        client.MaxResponseContentBufferSize = 1024 * 1024;
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Peramoto/0.1 (+https://github.com/apangilinan23/peramoto)");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
    builder.Services.AddScoped<BicamGeocodingService>();
    builder.Services.AddHostedService<BicamGeocodingWorker>();
}
builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();
if (!geocodingEnabled) app.Logger.LogInformation("Using local gazetteer suggestions; Nominatim geocoding is disabled.");

app.UseDefaultFiles();
app.MapStaticAssets();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.MapFallbackToFile("/index.html");

app.Run();
