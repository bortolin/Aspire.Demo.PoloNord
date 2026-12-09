using PoloNord.Slitta.Stato;

namespace PoloNord.Slitta.Api;

/// <summary>
/// Le API che l'AppHost usa per comandare la slitta (Custom Commands) e leggerne lo stato.
/// </summary>
public static class SlittaApi
{
    public static IEndpointRouteBuilder MapSlittaApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/stato", (SlittaState slitta) => slitta.Fotografia());

        api.MapGet("/carrello", (CarrelloState carrello) => carrello.Fotografia());

        api.MapPost("/renne/{nome}/{azione}", (string nome, string azione, SlittaState slitta) =>
            slitta.AzioneRenna(nome, azione)
                ? Results.Ok(slitta.Fotografia())
                : Results.NotFound($"La renna '{nome}' non conosce l'azione '{azione}'."));

        api.MapPost("/slitta/{azione}", (string azione, SlittaState slitta) =>
            slitta.AzioneSlitta(azione)
                ? Results.Ok(slitta.Fotografia())
                : Results.NotFound($"La slitta non conosce l'azione '{azione}'."));

        api.MapPost("/slitta/bufera", (string guida, Intensita? intensita, SlittaState slitta) =>
            slitta.Bufera(guida, intensita ?? Intensita.Forte)
                ? Results.Ok(slitta.Fotografia())
                : Results.NotFound($"Non c'è nessuna renna '{guida}' a guidare la slitta."));

        return app;
    }
}
