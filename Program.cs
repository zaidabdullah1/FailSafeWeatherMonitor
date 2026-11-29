using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using FailSafeWeatherMonitor.Data;
using FailSafeWeatherMonitor.Models;
using Microsoft.EntityFrameworkCore;
using Spectre.Console;

var factory = new WeatherDbContextFactory();

try
{
    using var db = factory.CreateDbContext([]);
    db.Database.Migrate();
}
catch (Exception ex)
{
    AnsiConsole.MarkupLine("[red]Kunde inte ansluta till databasen.[/]");
    AnsiConsole.WriteLine(ex.Message);
    AnsiConsole.WriteLine("Kontrollera att SQL Server LocalDB finns installerad.");
    return;
}

bool running = true;
while (running)
{
    AnsiConsole.Write(new Rule("[blue]FailSafe WeatherMonitor[/]"));
    var choice = AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title("Vad vill du göra?")
        .AddChoices("Importera data från fil", "Hämta väder från API", "Visa väderstatistik", "Avsluta"));

    switch (choice)
    {
        case "Importera data från fil": ImportFile(); break;
        case "Hämta väder från API": FetchWeather(); break;
        case "Visa väderstatistik": ShowStatistics(); break;
        case "Avsluta": running = false; break;
    }

    if (running)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("[grey]Tryck Enter för att fortsätta...[/]");
        Console.ReadLine();
    }
}

void ImportFile()
{
    var file = Path.Combine(AppContext.BaseDirectory, "weather_data.csv");
    var logFile = Path.Combine(AppContext.BaseDirectory, "bad_data.log");

    try
    {
        // Loggen skrivs över vid varje import.
        using var log = new StreamWriter(logFile, false);
        using var db = factory.CreateDbContext([]);
        var existing = db.WeatherDataPoints
            .Select(x => new { x.StationName, x.Timestamp })
            .AsEnumerable()
            .Select(x => (x.StationName, x.Timestamp))
            .ToHashSet();

        int imported = 0;
        int rejected = 0;
        int duplicates = 0;
        bool firstLine = true;

        foreach (string line in File.ReadLines(file))
        {
            if (firstLine)
            {
                firstLine = false;
                continue; // Rubrikerna i filen är inte mätdata.
            }

            string[] fields = line.Split('\t');
            if (fields.Length != 4 ||
                string.IsNullOrWhiteSpace(fields[0]) ||
                !DateTime.TryParseExact(fields[1], "yyyy-MM-dd HH:mm:ss",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime time) ||
                !double.TryParse(fields[2], NumberStyles.Float, CultureInfo.InvariantCulture, out double temp) ||
                !double.TryParse(fields[3], NumberStyles.Float, CultureInfo.InvariantCulture, out double humidity) ||
                temp < -60 || temp > 60 || humidity < 0 || humidity > 100)
            {
                log.WriteLine(line); // Spara exakt den felaktiga raden.
                rejected++;
                continue;
            }

            string station = fields[0].Trim();
            if (!existing.Add((station, time)))
            {
                duplicates++;
                continue;
            }

            db.WeatherDataPoints.Add(new WeatherDataPoint
            {
                StationName = station,
                Timestamp = time,
                Temperature = temp,
                Humidity = humidity,
                DataSource = "CSV-File"
            });
            imported++;
        }

        db.SaveChanges();
        AnsiConsole.MarkupLine($"[green]{imported} rader importerade, {rejected} rader förkastade på grund av fel.[/]");
        AnsiConsole.WriteLine($"{duplicates} dubbletter hoppades över.");
        AnsiConsole.WriteLine($"Felaktiga rader sparades i: {logFile}");
    }
    catch (Exception ex)
    {
        AnsiConsole.MarkupLine("[red]Det gick inte att läsa in filen.[/]");
        AnsiConsole.WriteLine(ex.Message);
    }
}

void FetchWeather()
{
    const string url = "https://api.open-meteo.com/v1/forecast?latitude=57.6832&longitude=11.9511&current=temperature_2m,relative_humidity_2m&timezone=GMT";

    try
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        string json = client.GetStringAsync(url).GetAwaiter().GetResult();
        using var document = JsonDocument.Parse(json);
        var current = document.RootElement.GetProperty("current");

        string dateText = current.GetProperty("time").GetString() ?? "";
        if (!DateTime.TryParseExact(dateText, "yyyy-MM-dd'T'HH:mm",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime time))
            throw new FormatException("API:et skickade ett datum som inte gick att läsa.");

        double temperature = current.GetProperty("temperature_2m").GetDouble();
        double humidity = current.GetProperty("relative_humidity_2m").GetDouble();
        if (temperature < -60 || temperature > 60 || humidity < 0 || humidity > 100)
            throw new FormatException("API:et skickade orimliga mätvärden.");

        using var db = factory.CreateDbContext([]);
        const string station = "Goteborg_API";
        bool exists = db.WeatherDataPoints.Any(x => x.StationName == station && x.Timestamp == time);
        if (exists)
        {
            AnsiConsole.MarkupLine("[yellow]Mätningen finns redan i databasen.[/]");
            return;
        }

        db.WeatherDataPoints.Add(new WeatherDataPoint
        {
            StationName = station,
            Timestamp = time,
            Temperature = temperature,
            Humidity = humidity,
            DataSource = "API"
        });
        db.SaveChanges();

        AnsiConsole.MarkupLine("[green]Väderdata sparades![/]");
        AnsiConsole.WriteLine($"Göteborg, {time:yyyy-MM-dd HH:mm} UTC: {temperature:F1} °C, luftfuktighet {humidity:F0} %");
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or FormatException or KeyNotFoundException or DbUpdateException)
    {
        AnsiConsole.MarkupLine("[red]Kunde inte hämta eller spara väderdata.[/]");
        AnsiConsole.WriteLine(ex.Message);
    }
}

void ShowStatistics()
{
    try
    {
        using var db = factory.CreateDbContext([]);
        var stations = db.WeatherDataPoints.Select(x => x.StationName).Distinct().OrderBy(x => x).ToList();

        if (stations.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]Det finns inga mätningar ännu. Importera data först.[/]");
            return;
        }

        AnsiConsole.MarkupLine("[blue]Mätstationer i databasen:[/]");
        foreach (string stationName in stations)
            AnsiConsole.WriteLine("- " + stationName);

        string selected = AnsiConsole.Prompt(new SelectionPrompt<string>()
            .Title("Välj station:").AddChoices(stations));

        var readings = db.WeatherDataPoints
            .Where(x => x.StationName == selected)
            .OrderBy(x => x.Timestamp)
            .ToList();

        var table = new Table().Border(TableBorder.Rounded);
        table.AddColumn("Tidpunkt");
        table.AddColumn("Temperatur");
        table.AddColumn("Luftfuktighet");
        table.AddColumn("Källa");

        foreach (var item in readings)
        {
            table.AddRow(item.Timestamp.ToString("yyyy-MM-dd HH:mm"),
                $"{item.Temperature:F1} °C", $"{item.Humidity:F1} %", item.DataSource);
        }
        AnsiConsole.Write(table);

        AnsiConsole.WriteLine($"Högsta temperatur: {readings.Max(x => x.Temperature):F1} °C");
        AnsiConsole.WriteLine($"Lägsta temperatur: {readings.Min(x => x.Temperature):F1} °C");
        AnsiConsole.WriteLine($"Medeltemperatur: {readings.Average(x => x.Temperature):F1} °C");
    }
    catch (Exception ex)
    {
        AnsiConsole.MarkupLine("[red]Kunde inte visa väderstatistik.[/]");
        AnsiConsole.WriteLine(ex.Message);
    }
}
// Jag är medveten om att detta kanske är simpel grundläggande kod, men jag ville använda mesta dels av tiden på sql delen.