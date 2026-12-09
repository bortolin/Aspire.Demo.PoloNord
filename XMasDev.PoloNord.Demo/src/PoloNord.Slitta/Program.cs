using System.Text.Json.Serialization;
using OpenTelemetry.Metrics;
using PoloNord.Slitta;
using PoloNord.Slitta.Api;
using PoloNord.Slitta.Components;
using PoloNord.Slitta.Stato;

// step-6: la slitta porta con sé la sua console, come Redis porta redis-cli.
if (args is ["repl", ..])
{
    return await PoloNord.Slitta.Repl.ConsoleDellaSlitta.AvviaAsync(args);
}

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Le renne attaccate alla slitta, così come le ha configurate l'AppHost.
builder.Services.Configure<SlittaOptions>(builder.Configuration.GetSection("Slitta"));
builder.Services.AddSingleton<SlittaState>();
builder.Services.AddHostedService<OrologioDelPoloNord>();
builder.Services.AddSingleton<CarrelloState>();

// Le metriche della slitta (energia e velocità delle renne) vanno in dashboard insieme a quelle standard.
builder.Services.AddSingleton<SlittaMetriche>();
builder.Services.ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddMeter(SlittaMetriche.NomeMeter));

// Se l'AppHost ha attaccato il carrello, configura il client e avvia il monitor.
builder.AddCarrelloClient();

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Crea subito le metriche: un singleton non richiesto da nessuno non verrebbe mai istanziato.
app.Services.GetRequiredService<SlittaMetriche>();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAntiforgery();

app.MapStaticAssets();
app.MapSlittaApi();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

await app.RunAsync();
return 0;
