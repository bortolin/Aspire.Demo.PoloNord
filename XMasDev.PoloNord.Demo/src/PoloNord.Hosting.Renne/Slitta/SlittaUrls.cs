using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;

namespace Aspire.Hosting;

/// <summary>
/// Le Custom Resource URL: link con nomi parlanti, nell'ordine giusto, e anche verso altre risorse.
/// </summary>
internal static class SlittaUrls
{
    public static IResourceBuilder<DotnetProjectResource> WithUrlDellaSlitta(this IResourceBuilder<DotnetProjectResource> slitta)
    {
        var https = slitta.GetEndpoint("https");

        return slitta
            // 1. Rinominare i link generati dagli endpoint: "https://localhost:7071" diventa "Guarda la slitta".
            .WithUrlForEndpoint("https", url =>
            {
                url.DisplayText = "🛷 Guarda la slitta";
                url.DisplayOrder = 100;
            })
            // 2. Nascondere dalla lista quello che serve solo nel dettaglio.
            .WithUrlForEndpoint("http", url =>
            {
                url.DisplayText = "Slitta (http)";
                url.DisplayLocation = UrlDisplayLocation.DetailsOnly;
            })
            // 3. Aggiungere link nuovi, costruiti sugli endpoint: il runbook e lo stato grezzo.
            .WithUrl(ReferenceExpression.Create($"{https}/manuale"), "📜 Manuale di volo")
            .WithUrls(ctx =>
            {
                ctx.Urls.Add(new ResourceUrlAnnotation
                {
                    Url = $"{https.Url}/api/stato",
                    DisplayText = "🔎 Stato (JSON)",
                    DisplayLocation = UrlDisplayLocation.DetailsOnly
                });
            });
    }

    /// <summary>
    /// 4. Un link su un container (il carrello) che punta a un'altra risorsa: l'inventario servito dalla slitta.
    /// Il carrello è un Redis "in confezione", ma i suoi link li decidiamo noi.
    /// </summary>
    public static IResourceBuilder<IResourceWithConnectionString> WithInventarioDeiRegali(
        this IResourceBuilder<IResourceWithConnectionString> carrello, IResourceBuilder<DotnetProjectResource> slitta)
    {
        var https = slitta.GetEndpoint("https");

        return carrello
            .WithUrl(ReferenceExpression.Create($"{https}/carrello"), "🎁 Inventario dei regali")
            // Gli endpoint del Redis servono ai programmi, non alle persone: solo nel dettaglio.
            .WithUrls(ctx =>
            {
                foreach (var url in ctx.Urls.Where(u => u.Endpoint is not null))
                {
                    url.DisplayLocation = UrlDisplayLocation.DetailsOnly;
                }
            });
    }

    /// <summary>
    /// 5. Un link su una risorsa SENZA processo, che punta all'endpoint di un'altra risorsa.
    /// Attenzione: <c>WithUrl</c> su una risorsa logica viene ignorato, perché gli URL dichiarativi
    /// li elabora l'orchestratore solo per progetti, container ed eseguibili.
    /// Una risorsa logica li pubblica da sé nello snapshot, quando l'endpoint della slitta è noto.
    /// </summary>
    public static Task PubblicaLibrettoAsync(
        ResourceNotificationService notifiche, RennaResource renna, EndpointReference slitta) =>
        notifiche.PublishUpdateAsync(renna, s => s with
        {
            Urls =
            [
                new UrlSnapshot("libretto", $"{slitta.Url}/renne/{renna.Name}", IsInternal: false)
                {
                    DisplayProperties = new UrlDisplayPropertiesSnapshot("📋 Libretto della renna", 0)
                }
            ]
        });
}
