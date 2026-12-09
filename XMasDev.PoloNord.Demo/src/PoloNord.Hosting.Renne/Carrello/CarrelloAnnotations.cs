namespace Aspire.Hosting.ApplicationModel;

/// <summary>Segna una risorsa connection string come "carrello del Polo Nord": la mette <c>AddCarrello</c>.</summary>
public sealed class CarrelloAnnotation : IResourceAnnotation
{
}

/// <summary>Il carrello attaccato dietro la slitta.</summary>
public sealed class CarrelloAttaccatoAnnotation(IResourceWithConnectionString carrello) : IResourceAnnotation
{
    public IResourceWithConnectionString Carrello { get; } = carrello;
}
