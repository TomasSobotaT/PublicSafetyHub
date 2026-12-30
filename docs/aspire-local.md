# Lokální vývoj PublicSafetyHub s .NET Aspire

**Cíl** — ve Visual Studiu vybrat `PublicSafetyHub.AppHost` jako jediný spouštěný projekt. Jedním F5 otevřít Aspire Dashboard a z něj web na [https://localhost:7102](https://localhost:7102). Z příkazové řádky bude stejným vstupem `dotnet run --project PublicSafetyHub.AppHost`.

Jde o plán pro ruční implementaci. Každý očíslovaný krok může být samostatný commit. **Po kroku 6 je hotová základní sestava.** Další kroky přidávej podle potřeby.

```text
PublicSafetyHub.AppHost
├── postgres       pgvector/pgvector:pg18 → databáze PublicSafetyHub
├── mailpit        SMTP + webová schránka
├── host           PublicSafetyHub.Host → API, OpenIddict, Blazor WASM, joby
└── opensearch     volitelný lokální uzel pro dokumenty
```

[Host](../PublicSafetyHub.Host/Program.cs) už poskytuje Blazor WASM ze stejného originu jako API. AppHost spouští jen Host. Samostatný Blazor server by vyžadoval další adresu a změny přihlášení. Mobile spouštěj zvlášť. NSwagClient zůstane nástrojem pro generování klienta. Ostatní knihovny se sestaví přes stávající reference. Produkčním vstupem zůstává Host.

## 0. Zaznamenat funkční výchozí stav

- [ ] Z kořene solution ověř SDK pro `net10.0`, důvěryhodný vývojový certifikát a běžící Docker Desktop s Linux kontejnery.

```powershell
dotnet --list-sdks
dotnet dev-certs https --check --trust
docker info
dotnet build PublicSafetyHub.Host/PublicSafetyHub.Host.csproj -p:StartDevelopmentDatabase=false
```

- [ ] Ověř v User Secrets **Hostu** stávající `AuthOptions:SigningPrivateKey` a `AuthOptions:EncryptionKey`. Zachovej i úložiště klíčů Data Protection. Tajné hodnoty nekopíruj do AppHost.cs, launchSettings ani Blazoru.
- [ ] [Compose](../PublicSafetyHub.Host/compose.yaml) používá port 5433 a **tmpfs**. Pokud chceš zachovat současná data, udělej export ještě před zastavením kontejneru. Nový svazek Aspire je automaticky nepřevezme.

**Hotovo, když** se sestaví samotný Host bez spouštění Compose. Případné chyby řeš před přidáním Aspire.

## 1. Odstranit původní spouštění Dockeru a Compose

- [ ] Po případné záloze z kroku 0 ukonči starou databázi příkazem `docker compose -f PublicSafetyHub.Host/compose.yaml down`. Tento jednorázový krok proveď ještě před odstraněním souboru, pokud původní kontejner existuje.
- [ ] V [Directory.Build.targets Hostu](../PublicSafetyHub.Host/Directory.Build.targets) odstraň vlastnost `StartDevelopmentDatabase`, související `DisableFastUpToDateCheck`, celý target `StartDevelopmentDatabaseContainer` včetně `docker desktop start` a kopírování `compose.yaml` do výstupu. Zachovej obě pravidla pro vyloučení `.local`.
- [ ] Odstraň `PublicSafetyHub.Host/compose.yaml`. Vlastní Dockerfile v projektu nyní není. AppHost použije hotové image a Host spustí jako .NET projekt.
- [ ] Z `appsettings.Development.json` Hostu odeber pevné připojení `DefaultConnection` na port 5433. Od kroku 4 bude lokální připojení dodávat Aspire. Mezi kroky 1 a 4 ověřuj pouze sestavení Hostu.

**Hotovo, když** `dotnet build PublicSafetyHub.Host` projde i s vypnutým Docker Desktopem a bez přepínače MSBuild. Při spuštění AppHostu s kontejnery musí být dostupný kontejnerový runtime, například Docker Desktop. Start a propojení všech lokálních kontejnerů řídí výhradně Aspire.

## 2. Přidat prázdný AppHost

- [ ] Vytvoř projekt z C# šablony Aspire AppHost pro .NET 10. Vyber jednu stabilní kompatibilní řadu Aspire a sjednoť verze SDK a hostingových integrací. Pokud šablona chybí, nainstaluj ji prvním příkazem.

```powershell
dotnet new install Aspire.ProjectTemplates
dotnet new aspire-apphost -n PublicSafetyHub.AppHost -f net10.0
dotnet sln PublicSafetyHub.slnx add PublicSafetyHub.AppHost/PublicSafetyHub.AppHost.csproj
dotnet add PublicSafetyHub.AppHost reference PublicSafetyHub.Host/PublicSafetyHub.Host.csproj
dotnet build PublicSafetyHub.AppHost
```

- [ ] Nastav AppHost jako startup projekt. Nech v něm zatím jen vytvoření builderu a `Build().Run()`. Host nepřidávej do modelu, dokud nemá určenou databázi.

**Hotovo, když** se otevře dashboard bez aplikačních prostředků. Projektová reference směřuje z AppHostu do Hostu. [Úvod do AppHostu](https://aspire.dev/get-started/app-host/)

## 3. Spustit PostgreSQL 18 s pgvector

- [ ] Do AppHostu přidej NuGet `Aspire.Hosting.PostgreSQL`. Pomocí `AddPostgres("postgres")` vytvoř server, nastav `WithImage("pgvector/pgvector", "pg18")` a přes `AddDatabase("pshdb", "PublicSafetyHub")` pojmenuj prostředek a skutečnou databázi. Hostitelský port nech dynamický.
- [ ] Doporučuji pojmenovaný svazek `psh-dev-pg18`, aby články a placené embeddingy přežily restart. Pro PG18 připoj svazek explicitně přes `WithVolume("psh-dev-pg18", "/var/lib/postgresql")`. U tagu `pg18` nespoléhej na odvození verze z čísla na začátku tagu. [Umístění dat PostgreSQL 18](https://aspire.dev/integrations/databases/postgres/postgres-host/#postgresql-18-data-directory-change)
- [ ] Pro opakované starty použij stabilní heslo z tajného parametru AppHostu uloženého v jeho User Secrets. Změna hesla v konfiguraci sama nepřenastaví účet v existujícím svazku.

**Hotovo, když** dashboard ukazuje připravenou databázi a v ní dotaz `SELECT default_version FROM pg_available_extensions WHERE name = 'vector';` vrátí verzi. Tím je ověřena dostupnost rozšíření před migracemi.

## 4. Připojit Host a Blazor

- [ ] Do modelu přidej projekt Host s profilem `https` z [launchSettings.json](../PublicSafetyHub.Host/Properties/launchSettings.json). Pokud se prostředek databáze z kroku 3 jmenuje v C# `database`, základ zapojení vypadá takto.

```csharp
var host = builder.AddProject<Projects.PublicSafetyHub_Host>("host", launchProfileName: "https")
    .WithReference(database, connectionName: "DefaultConnection")
    .WaitFor(database)
    .WithHttpHealthCheck("/health");
```

- [ ] Ověř, že Aspire předává `ConnectionStrings__DefaultConnection`. Tento klíč používá EF Core i Serilog. Zachovej [registraci databáze](../PublicSafetyHub.Host/BuilderExtensions/DatabaseServiceCollectionExtension.cs) s `UseVector()`, OpenIddict a vývojovým `MigrateAsync()`. Druhý DbContext ani migrační proces nejsou potřeba.
- [ ] Zachovej veřejnou adresu `https://localhost:7102` pro issuer, návrat na `/authentication/login-callback` a NSwag. Zkontroluj adresu v dashboardu a přesměrování z HTTP. Při kolizi nejprve zastav samostatně běžící Host. [Profily a porty Aspire](https://aspire.dev/integrations/dotnet/launch-profiles/)
- [ ] Pro první běh předej přes `WithEnvironment` hodnotu `false` pro `EmailOptions__Smtp__Enabled`, `ArmyArticleImportOptions__Enabled`, `PoliceArticleImportOptions__Enabled`, `FirefightersArticleImportOptions__Enabled` a `ArticleEmbeddingOptions__Enabled`. Přepiš `OpenAiOptions__ApiKey` na prázdnou hodnotu i při existujícím klíči Hostu. `MainArticleJob` má vlastní kontrolu klíče a modelů. Před zapnutím AI pro dokumenty mu doporučuji přidat samostatný přepínač.

**Hotovo, když** fungují web, přihlášení, `/health` a `/openapi/v1.json`. V databázi Aspire ověř historii migrací a `SELECT extversion FROM pg_extension WHERE extname = 'vector';`. Samotný HTTP 200 na současném `/health` připojení k DB nedokazuje. Po restartu ověř zachování dat.

## 5. Přidat kontejner Mailpit

- [ ] Pomocí `AddContainer` přidej `axllent/mailpit` s konkrétním stabilním tagem. Vystav HTTP endpoint `ui` na cílovém portu 8025 a TCP endpoint `smtp` na cílovém portu 1025. Porty na počítači nech přidělit Aspire, přístup omez na localhost. Relay a forwarding ponech vypnuté.
- [ ] Otevři schránku z dashboardu. SMTP v Hostu zatím nech vypnuté. [Nastavení Mailpitu](https://mailpit.axllent.org/docs/configuration/runtime-options/)

**Hotovo, když** se zobrazí prázdná webová schránka a dashboard rozlišuje adresy UI a SMTP.

## 6. Přesměrovat odchozí poštu

[EmailRepository](../PublicSafetyHub.Integration/Repositories/EmailRepository.cs) při `UseSsl=false` vyžaduje STARTTLS. [Výchozí SMTP Mailpitu](https://mailpit.axllent.org/docs/configuration/smtp/) přijímá nešifrovaná spojení. Pouhá výměna portu tedy nestačí.

- [ ] Pro nejmenší zásah do aplikace nastav Mailpitu `MP_SMTP_TLS_CERT` a `MP_SMTP_TLS_KEY`. Připoj soubory pouze pro čtení mimo Git. Certifikát musí být důvěryhodný pro Host a platný pro jméno použité k připojení, například `localhost`. Zachovej `UseSsl=false` pro STARTTLS a ověřování certifikátu.
- [ ] Pokud nechceš spravovat certifikát, alternativou je explicitní volba pro nešifrovaný SMTP pouze v Development na loopbacku. Kontrolu prostředí proveď v Hostu, režim `SecureSocketOptions.None` použij jen po této validaci. Stávající význam `UseSsl=false` zachovej.
- [ ] Nahraď dočasné vypnutí SMTP z kroku 4. Pro `EmailOptions__Smtp__` předej následující hodnoty. Dynamický port získej z `mailpit.GetEndpoint("smtp").Property(EndpointProperty.Port)`.

| Klíč za prefixem | Lokální hodnota |
| --- | --- |
| `Enabled` | `true` |
| `Host` | `localhost` |
| `Port` | přidělený port endpointu SMTP |
| `UseSsl` | `false` pro STARTTLS |
| `FromAddress` | `noreply@publicsafetyhub.test` |
| `Username`, `Password` | obě explicitně prázdné, aby se nepoužily údaje z User Secrets |

**Hotovo, když** zpráva odeslaná aplikací na adresu v doméně `.test` skončí v Mailpitu. Příchozí IMAP a import HZS mají vlastní konfiguraci a zůstávají oddělené.

## 7. Volitelně přepínat OpenSearch

Články používají PostgreSQL a pgvector. [Dokumenty pro chat](opensearch.md) používají samostatný index. Pro tento projekt doporučuji zachovat klienta `OpenSearch.Client` a přepínat pouze konfiguraci. V AppHostu zaveď vlastní volbu `SearchMode` pro výběr prostředí, například pod klíčem `LocalDevelopment:OpenSearchMode`, odděleně od režimu vyhledávacího dotazu.

| Hodnota | Co spustit | Kdy ji použít |
| --- | --- | --- |
| `Off` (výchozí) | Bez kontejneru, v Hostu přepsat URL, uživatele a heslo na prázdné hodnoty | Web, články, pošta. Dokumentové operace s neplatným připojením selžou při použití. |
| `Aiven` | Bez kontejneru, načíst HTTPS URL a přihlášení z User Secrets Hostu | Nejrychlejší ověření proti skutečné službě. Použít vývojový účet a samostatný index, například `chat-documents-dev`. |
| `Local` | Jeden kontejner OpenSearch, vlastní index a lokální údaje | Opakovaná práce s dokumenty bez zápisu do Aivenu. |

### 7a. Nejdřív ověřit Aiven

- [ ] Zjisti verzi serveru z konzole nebo `GET /` a dostupnost k-NN podle oprávnění účtu. Verze konkrétní služby není v repozitáři. Podle [konfigurace Aivenu](opensearch.md) nastav `OpenSearchOptions:Url`, `Username`, `Password` a `DocumentsIndex`. Ověř práva k vytvoření indexu, úpravě mappingu, zápisu a čtení.
- [ ] Zkontroluj skutečný dotaz z [DocumentSearchRepository](../PublicSafetyHub.Integration/Repositories/DocumentSearchRepository.cs). Vyžaduje český analyzér, `knn_vector` o 1536 rozměrech a `script_score` s `lang=knn`, `source=knn_score`, `space_type=cosinesimil`. Pro [přesné hledání](https://docs.opensearch.org/latest/search-plugins/knn/knn-score-script/) není potřeba ANN index ani serverová hybridní pipeline.

### 7b. Potom přidat lokální uzel

- [ ] Přes `AddContainer` použij `opensearchproject/opensearch` s pevným tagem podle Aivenu, ideálně stejnou verzí. Nastav `discovery.type=single-node`, REST endpoint na cílovém portu 9200 a samostatný svazek na `/usr/share/opensearch/data`. Pro první start ověř paměť Dockeru a požadavek na `vm.max_map_count` podle [návodu OpenSearch](https://docs.opensearch.org/latest/quickstart/).
- [ ] Ponech Security plugin, nastav lokální tajné heslo a důvěryhodný REST certifikát pro localhost. Výchozí demo certifikát může selhat na důvěře nebo jménu. [Registrace klienta](../PublicSafetyHub.Host/BuilderExtensions/OpenSearchServiceCollectionExtension.cs) vyžaduje HTTPS a Basic Auth. Předávej `OpenSearchOptions__Url` z HTTPS endpointu, lokální `Username`, `Password` a `DocumentsIndex=chat-documents-local`. Nepřebírej údaje Aivenu.
- [ ] Připravenost ověř přes cluster health s autentizací. U jednoho uzlu mohou nepřiřazené repliky způsobit stav yellow. Povinné čekání na OpenSearch nepřidávej do běžného startu webu.

**Hotovo, když** stejný postup přes `IDocumentService` na obou prostředích uloží neškodný dokument, po refreshi jej najde přes FullText, Semantic i Hybrid a aktualizuje pod stejným ID. Zápis a poslední dva režimy vyžadují OpenAI. Lokální OpenSearch tedy sám o sobě nezajistí offline generování embeddingů. Před přepnutím zpět na Off ověř, že se v Aivenu nezměnil produkční index.

## 8. Doporučené dokončení

- [ ] **Diagnostika.** Nejprve ověř konzoli Hostu v dashboardu. Potom napoj existující [OpenTelemetry](../PublicSafetyHub.Host/BuilderExtensions/OpenTelemetryServiceCollectionExtension.cs) a [Serilog](../PublicSafetyHub.Host/BuilderExtensions/LoggingExtension.cs) na lokální OTLP endpoint Aspire. Sjednoť protokol, hlavičky a cesty pro HTTP/protobuf. Ověř jednu trasu, metriku a související log bez duplicit. ServiceDefaults přidej až při potřebě sdílet registrace s dalším procesem.
- [ ] **Data.** Zapínej importy po jednom. Nejprve ověř články a fulltext, pak vědomě povol placené embeddingy a sémantické hledání. Volitelně přidej pgAdmin přes integraci PostgreSQL. OpenSearch Dashboards přidej jen při potřebě ručně prohlížet indexy.
- [ ] **Předání.** Do README doplň spuštění přes F5 nebo `dotnet run --project PublicSafetyHub.AppHost`, volbu OpenSearch a zálohu svazků před resetem. V aktuálních návodech pro [přihlášení](authentication.md), [logování](logging.md) a [OpenSearch](opensearch.md) odstraň zastaralé pokyny ke Compose a přepínači `StartDevelopmentDatabase`.
- [ ] **Závěrečná kontrola.** Spusť níže uvedené příkazy. Celá solution může vyžadovat i workloady pro Mobile. Ověř, že Release publish Hostu obsahuje Blazor a funguje nezávisle na AppHostu.

```powershell
dotnet build PublicSafetyHub.AppHost
dotnet build PublicSafetyHub.slnx
dotnet publish PublicSafetyHub.Host -c Release
git diff --check
```
