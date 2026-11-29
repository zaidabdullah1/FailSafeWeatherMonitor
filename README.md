

I den här uppgiften har jag skapat ett konsolprogram i C# som samlar in och sparar väderdata i en databas. Jag har använt SQL Server och Entity Framework Core för att hantera databasen och Spectre.Console för att skapa menyn.


Programmet har en meny med fyra alternativ:

1. Importera väderdata från en CSV-fil.
2. Hämta aktuell väderdata från Open-Meteo API.
3. Visa väderstatistik för olika mätstationer.
4. Avsluta programmet.

När man importerar CSV-filen kontrollerar programmet att värdena är rimliga. Felaktiga rader hoppas över och sparas i filen bad_data.log.

Programmet kontrollerar också om en mätning redan finns i databasen så att samma mätning inte sparas flera gånger.

## Databasen

Jag har använt EF Core Code First för att skapa databasen.

Tabellen weatherdatapoints innehåller:

- Id
- StationName
- Timestamp
- Temperature
- Humidity
- DataSource

Jag har också använt Migrations för att skapa databastabellen. Anslutningssträngen finns i appsettings.json.


Jag har testat programmet

CSV-filen innehåller 200 rader. Vid första importen sparades 186 rader i databasen och 14 felaktiga rader förkastades.

Jag testade även att importera filen igen. Då hoppade programmet över de 186 mätningarna eftersom de redan fanns i databasen.

Jag har också testat att hämta väderdata från Open-Meteo och att visa statistik för olika mätstationer. Programmet visar högsta, lägsta och genomsnittliga temperatur med hjälp av LINQ.


Jag har använt tryparse och kontrollerat mätvärdena innan de sparas. Jag har även använt try-catch för att hantera fel vid filinläsning och api-anrop.

På så sätt kan programmet visa ett felmeddelande istället för att avslutas om något går fel.