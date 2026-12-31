# PublicSafetyHub.Test.E2E

Projekt je připravený pro scénáře, které projdou uživatelským rozhraním Blazoru až k běžícímu API. Zatím obsahuje konfiguraci adresy aplikace. Spouštěč testů, ovládání prohlížeče a samotné scénáře zatím nejsou přidané.

## Cílová aplikace

Po spuštění projektu PublicSafetyHub.AppHost je web dostupný na výchozí adrese https://localhost:7102/. Pro jinou instanci nastav před spuštěním proměnnou prostředí v PowerShellu.

```powershell
$env:PSH_E2E_BASE_URL = "https://localhost:7202/"
```

Scénáře ve složce `Tests` budou používat `E2EConfiguration.BaseAddress`. Databázi určuje spuštěná instance API. Výchozí web v Aspire používá vývojovou databázi `PublicSafetyHub`. Samostatná databáze `PublicSafetyHub_Test` a seed integračních testů se na tento web automaticky nevztahují.
