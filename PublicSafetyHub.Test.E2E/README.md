# PublicSafetyHub.Test.E2E

[Plán krok za krokem, inicializace, data-testid a první scénáře](PLAN.md)

Projekt používá xUnit a Microsoft Playwright pro scénáře, které projdou uživatelským rozhraním Blazoru až k běžícímu API. První [test cookie lišty](Tests/CookieBannerTests.cs) ověřuje, že po odmítnutí volitelných cookies i po přijetí všech cookies zůstane lišta skrytá i po obnovení stránky.

## Cílová aplikace

Spusť Docker a běžný PublicSafetyHub.AppHost přes F5 nebo v prvním terminálu.

```powershell
dotnet run --project PublicSafetyHub.AppHost
```

Počkej v Aspire na připravenou databázi `pshdb-e2e`. V druhém terminálu spusť po instalaci Chromium následující příkaz nebo použij Test Explorer.

```powershell
dotnet test PublicSafetyHub.Test.E2E
```

| Prostředí | PostgreSQL | Web |
| --- | --- | --- |
| Vývoj | `PublicSafetyHub` | https://localhost:7102/ |
| Integrace | `PublicSafetyHub_Test` na portu 5433 | Interní TestServer |
| E2E | `PublicSafetyHub_E2E` na portu 5434 | Kestrel na https://localhost:7202/ po dobu běhu kolekce |

Každou E2E testovací třídu označ `[Collection(nameof(E2ECollection))]` a odvoď z `E2ETestBase`. xUnit vytvoří jednu [factory](Infrastructure/E2EWebApplicationFactory.cs) pro celou kolekci. Při startu serveru [inicializátor](Infrastructure/E2EDatabaseInitializer.cs) ověří název databáze, provede migrace a připraví 30 článků. Playwright otevírá pro každý test nový kontext. Po skončení kolekce xUnit zastaví server. Dvě samostatná spuštění E2E na stejném počítači by soupeřila o port 7202.

Lokální Kestrel potřebuje důvěryhodný vývojový certifikát pro localhost. Při potížích s certifikátem použij `dotnet dev-certs https --trust`.

[DataSeedHelper](Helpers/DataSeedHelper.cs) vloží 30 článků jen do prázdné tabulky. Při dalším spuštění testů se stejným AppHostem data zůstanou beze změny. I jeden logicky smazaný článek znamená, že tabulka obsahuje data. Po změně seedu restartuj AppHost, aby vznikl nový dočasný kontejner `postgres-e2e`, a spusť E2E testy znovu.

Na úvodu se zobrazí 20 článků Armády, po načtení dalších jich bude 30. [Přehled dat a scénářů](PLAN.md)

## Instalace Chromium na Windows x64 bez PowerShellu 7

Z kořene řešení spusť po prvním sestavení a po aktualizaci Playwrightu tyto příkazy. Node je součástí výstupu sestavení.

```powershell
dotnet build .\PublicSafetyHub.Test.E2E
$driver = ".\PublicSafetyHub.Test.E2E\bin\Debug\net10.0\.playwright"
& "$driver\node\win32_x64\node.exe" "$driver\package\cli.js" install chromium
```

## Budoucí E2E job v GitHub Actions

Na `ubuntu-latest` zařaď po sestavení E2E projektu v konfiguraci Release a před spuštěním testů tento krok. Přepínač `--with-deps` doinstaluje i systémové knihovny. Ve stejném jobu připrav PostgreSQL s pgvector podle [konfigurace E2E](appsettings.E2E.json) a HTTPS certifikát pro localhost, kterému Chromium důvěřuje. Kestrel spouští testovací projekt.

```yaml
- name: Install Chromium for Playwright
  run: pwsh ./PublicSafetyHub.Test.E2E/bin/Release/net10.0/playwright.ps1 install --with-deps chromium
```
