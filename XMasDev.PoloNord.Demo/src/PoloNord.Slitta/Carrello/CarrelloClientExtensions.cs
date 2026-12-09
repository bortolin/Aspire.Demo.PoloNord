using Microsoft.Extensions.Hosting;
using PoloNord.Slitta.Stato;

namespace PoloNord.Slitta;

public static class CarrelloClientExtensions
{
    public static IHostApplicationBuilder AddCarrelloClient(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        if (builder.Configuration["Slitta:Carrello"] is not { Length: > 0 } carrello)
        {
            return builder;
        }

        builder.AddRedisClient(carrello);
        builder.Services.AddHostedService<GuardaNelCarrello>();

        return builder;
    }
}
