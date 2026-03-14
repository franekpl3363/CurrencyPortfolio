# Currency Portfolio API

Aplikacja .NET 8 do zarządzania portfelami walutowymi z automatyczną synchronizacją kursów z tabeli B NBP.

## Co robi

- Pobiera cyklicznie kursy walut z [tabeli B NBP](https://api.nbp.pl) i zapisuje je w bazie danych (SQLite)
- Pozwala tworzyć i nazywać portfele, listować je razem z ich zawartością
- Obsługuje transakcje: zasilenie portfela, wypłata, konwersja walut za pośrednictwem PLN

## Wymagania

- .NET SDK 8.0+

## Uruchomienie

```powershell
dotnet run --project .\src\CurrencyPortfolio.Api
```

Migracje bazy danych są stosowane automatycznie przy starcie. Po uruchomieniu:

- Swagger UI: http://localhost:5135/swagger
- Health check: http://localhost:5135/health
- Synchronizacja kursów NBP wykonuje się natychmiast po starcie, kolejna zaplanowana na 12:30 (Europe/Warsaw)

## Konfiguracja

Parametry synchronizacji w `src/CurrencyPortfolio.Api/appsettings.json`:

```json
{
  "ExchangeRateSync": {
    "NbpApiBaseUrl": "https://api.nbp.pl",
    "TimeZoneId": "Europe/Warsaw",
    "ScheduledLocalTime": "12:30",
    "SyncOnStartup": true,
    "HttpTimeoutSeconds": 30
  }
}
```

## Endpointy

| Metoda | Ścieżka | Opis |
|--------|---------|------|
| GET | `/api/exchange-rates/latest` | Najnowsze kursy z tabeli B |
| POST | `/api/wallets` | Utwórz portfel |
| GET | `/api/wallets` | Lista portfeli z saldami |
| GET | `/api/wallets/{id}` | Szczegóły portfela |
| POST | `/api/wallets/{id}/deposits` | Zasilenie portfela |
| POST | `/api/wallets/{id}/withdrawals` | Wypłata z portfela |
| POST | `/api/wallets/{id}/conversions` | Konwersja walut (przez PLN) |
| GET | `/api/wallets/{id}/transactions` | Historia transakcji |

## Testy

```powershell
dotnet test
```

## Struktura projektu

```
src/
├── CurrencyPortfolio.Api            # Kontrolery, middleware, konfiguracja
├── CurrencyPortfolio.Application    # Logika aplikacyjna (handlery, komendy)
├── CurrencyPortfolio.Domain         # Encje domenowe, value objects
└── CurrencyPortfolio.Infrastructure # EF Core, klient NBP, scheduling

tests/
├── CurrencyPortfolio.UnitTests
└── CurrencyPortfolio.IntegrationTests
```

## Technologie

- ASP.NET Core 8 (Web API, kontrolery)
- Entity Framework Core 8 + SQLite
- xUnit + FluentAssertions
