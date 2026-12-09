using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using PoloNord.Slitta.Stato;

namespace PoloNord.Slitta.Repl;

/// <summary>
/// La console "slitta>": la CLI operativa della slitta, come redis-cli per Redis.
/// Si avvia con <c>PoloNord.Slitta repl &lt;url&gt;</c> e parla con le stesse API dei Custom Commands.
/// </summary>
public static class ConsoleDellaSlitta
{
    private const string Reset = "\u001b[0m";
    private const string Grassetto = "\u001b[1m";
    private const string Rosso = "\u001b[31m";
    private const string Verde = "\u001b[32m";
    private const string Giallo = "\u001b[33m";
    private const string Blu = "\u001b[36m";
    private const string Grigio = "\u001b[90m";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task<int> AvviaAsync(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        var url = args.Length > 1 ? args[1].TrimEnd('/') : "http://localhost:5010";
        using var http = new HttpClient { BaseAddress = new Uri(url + "/") };

        Console.WriteLine($"{Grassetto}🛷 Console della slitta del Polo Nord{Reset} {Grigio}({url}){Reset}");
        Console.WriteLine($"{Grigio}Scrivi {Reset}aiuto{Grigio} per l'elenco dei comandi.{Reset}");
        Console.WriteLine();

        while (true)
        {
            Console.Write($"{Rosso}slitta>{Reset} ");
            var riga = Console.ReadLine();
            if (riga is null)
            {
                return 0; // terminale chiuso
            }

            var parole = riga.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parole.Length == 0)
            {
                continue;
            }

            try
            {
                switch (parole[0].ToLowerInvariant())
                {
                    case "aiuto" or "help" or "?":
                        Aiuto();
                        break;
                    case "esci" or "exit" or "quit":
                        Console.WriteLine("🎄 Buon Natale!");
                        return 0;
                    case "stato" or "renne":
                        Stampa(await LeggiAsync(http));
                        break;
                    case "guarda":
                        await GuardaAsync(http);
                        break;
                    case "atterra" or "decolla":
                        Stampa(await InviaAsync(http, $"api/slitta/{parole[0].ToLowerInvariant()}"));
                        break;
                    case "bufera" when parole.Length >= 2:
                        var intensita = parole.Length >= 3 ? parole[2] : "Forte";
                        Stampa(await InviaAsync(http, $"api/slitta/bufera?guida={Uri.EscapeDataString(parole[1])}&intensita={Uri.EscapeDataString(intensita)}"));
                        break;
                    case var nome when parole.Length >= 2:
                        // "<renna> <azione>", per esempio "rudolph carote"
                        Stampa(await InviaAsync(http, $"api/renne/{Uri.EscapeDataString(nome)}/{Uri.EscapeDataString(parole[1])}"));
                        break;
                    default:
                        Console.WriteLine($"{Giallo}🤔 Non conosco \"{riga}\". Scrivi aiuto.{Reset}");
                        break;
                }
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"{Rosso}❌ {ex.Message}{Reset}");
            }
        }
    }

    private static void Aiuto()
    {
        Console.WriteLine($"""
              {Grassetto}stato{Reset}                        le renne e la loro energia
              {Grassetto}guarda{Reset}                       stato dal vivo (un tasto per uscire)
              {Grassetto}<renna> carote|turbo|riposo{Reset}  per esempio: rudolph carote
              {Grassetto}atterra{Reset} / {Grassetto}decolla{Reset}            la slitta tocca terra o riparte
              {Grassetto}bufera <renna> [Leggera|Forte|Tormenta]{Reset}
              {Grassetto}esci{Reset}
            """);
    }

    private static async Task GuardaAsync(HttpClient http)
    {
        Console.Write("\u001b[?25l"); // nasconde il cursore
        try
        {
            while (!Console.KeyAvailable)
            {
                var stato = await LeggiAsync(http);
                Console.Write("\u001b[2J\u001b[H"); // pulisce lo schermo
                Console.WriteLine($"{Grassetto}🛷 La slitta dal vivo{Reset} {Grigio}(premi un tasto per tornare al prompt){Reset}\n");
                Stampa(stato);
                await Task.Delay(500);
            }
            Console.ReadKey(intercept: true);
        }
        finally
        {
            Console.Write("\u001b[?25h");
        }
    }

    private static async Task<SlittaSnapshot> LeggiAsync(HttpClient http) =>
        await http.GetFromJsonAsync<SlittaSnapshot>("api/stato", Json) ?? new SlittaSnapshot(false, []);

    private static async Task<SlittaSnapshot> InviaAsync(HttpClient http, string percorso)
    {
        using var risposta = await http.PostAsync(percorso, null);
        if (!risposta.IsSuccessStatusCode)
        {
            throw new HttpRequestException(await risposta.Content.ReadAsStringAsync());
        }

        Console.WriteLine($"{Verde}✔ fatto{Reset}");
        return await risposta.Content.ReadFromJsonAsync<SlittaSnapshot>(Json) ?? new SlittaSnapshot(false, []);
    }

    private static void Stampa(SlittaSnapshot stato)
    {
        Console.WriteLine($"  {(stato.InVolo ? "🛫 in volo" : "❄️ a terra")} · velocità {stato.VelocitaTotale:0.#}");
        if (stato.Bufera is { } b)
        {
            Console.WriteLine($"  {Blu}❄️ bufera {b.Intensita.ToString().ToLowerInvariant()}, guida {b.Guida}, ancora {b.SecondiRimasti}s{Reset}");
        }

        foreach (var r in stato.Renne)
        {
            var colore = r.Energia < 30 ? Rosso : r.Energia < 60 ? Giallo : Verde;
            var pieni = r.Energia / 10;
            var barra = new string('█', pieni) + new string('░', 10 - pieni);
            var naso = r.NasoRosso ? $"{Rosso}●{Reset}" : " ";
            Console.WriteLine($"  🦌 {r.Nome,-10} {colore}{barra}{Reset} {r.Energia,3}%  {naso} {Descrivi(r.Condizione)}");
        }
        Console.WriteLine();
    }

    private static string Descrivi(Condizione c) => c switch
    {
        Condizione.InVolo => "in volo",
        Condizione.Turbo => $"{Giallo}⚡ turbo!{Reset}",
        Condizione.Stanca => $"{Giallo}stanca{Reset}",
        Condizione.Dorme => $"{Rosso}😴 dorme{Reset}",
        Condizione.ARiposo => $"{Blu}a riposo{Reset}",
        Condizione.ATerra => "a terra",
        _ => c.ToString()
    };
}
