# PublicSafetyHub

[Live demo (Czech)](https://publicsafetyhub.runasp.net/) · [AI features](#ai-features) · [Run locally](#run-locally) · [Architecture](#architecture) · [Solution structure](#solution-structure) · [Web sign-in](#web-sign-in) · [Tests](#tests)

## 🎯 What this project is (and is not)

**What it is** — A full-stack .NET application that collects public news reports from the Czech police, fire service and army. You can search the articles by keyword, by meaning or both. An AI assistant answers questions using the articles and links back to its sources.

**What it is not** — PublicSafetyHub isn't an official government portal, a commercial product or a production-ready service. It's my **learning sandbox**. I use it to try out new .NET features, architectural patterns, authentication flows, AI agents and observability tools in one application.

**Who it's for** — Mostly me. If you're curious about how Blazor WebAssembly, OpenIddict, retrieval-augmented generation (RAG) and OpenTelemetry fit together, you can run the app locally and follow a request from the browser through the API to PostgreSQL.

![PublicSafetyHub on desktop with the chat panel open beside the news feed](docs/images/overview-chat.png)

<p align="center">
  <img src="docs/images/mobile.png" width="32%" alt="Mobile web view of the news feed" />
  <img src="docs/images/mobile-filters.png" width="32%" alt="Mobile search filters for keywords, semantic search and publication dates" />
</p>

## AI features

PublicSafetyHub uses Microsoft Agent Framework and the OpenAI API for three agents.

- **SearchAgent** searches articles in PostgreSQL and documents in OpenSearch. The [chat](PublicSafetyHub.Application/Services/ChatService.cs) shows source links and keeps the context for follow-up questions.
- **InternalAgent** retrieves article statistics and sends emails at the user's request. Only users with the `PowerUser` or `Admin` role can use this agent and web search.
- **MainArticleAgent** picks a story from the past 24 hours, writes a Czech headline and prepares the prompt that the [featured story service](PublicSafetyHub.Application/Services/MainArticleService.cs) uses to generate the illustration.

## Run locally

You'll need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and Docker running Linux containers. The feed and full-text search work without an OpenAI key.

```sh
git clone https://github.com/TomasSobotaT/PublicSafetyHub.git
cd PublicSafetyHub
dotnet dev-certs https --trust
```

### 1. Create local signing and encryption keys

The host needs both keys even if you only want to browse articles. Run **one** of the following from the repository root. Skip this step if you already have both keys in the host's .NET User Secrets.

<details>
<summary>PowerShell 7.4+</summary>

```powershell
$rsa = [System.Security.Cryptography.RSA]::Create(2048)
$key = [System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32)
@{
    'AuthOptions:SigningPrivateKey' = $rsa.ExportPkcs8PrivateKeyPem()
    'AuthOptions:EncryptionKey' = [Convert]::ToBase64String($key)
} | ConvertTo-Json | dotnet user-secrets set --project PublicSafetyHub.Host
$rsa.Dispose()
```

</details>

<details>
<summary>Bash with OpenSSL and jq</summary>

```bash
openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 |
  jq -Rs --arg enc "$(openssl rand -base64 32)" \
    '{"AuthOptions:SigningPrivateKey": ., "AuthOptions:EncryptionKey": $enc}' |
  dotnet user-secrets set --project PublicSafetyHub.Host
```

</details>

### 2. Start Aspire

```sh
dotnet run --project PublicSafetyHub.AppHost --launch-profile https
```

Open the dashboard URL printed in the terminal. Once `host` is healthy, go to [localhost:7102](https://localhost:7102/). The host applies EF Core migrations in development and serves both the API and the Blazor app.

If you register an account, open **Mailpit** in the dashboard to find the confirmation email.

### Enable OpenAI locally (optional)

Chat and embedding generation use the OpenAI API. **API calls can incur charges.** A scheduled job can also use the key to select a featured story and generate an illustration.

1. Stop Aspire. In the User Secrets for `PublicSafetyHub.Host`, set `OpenAiOptions:ApiKey` to your own key. Keep it out of the repository and the Blazor client.
   In PowerShell 7.4+, you can enter the key at a masked prompt.

   ```powershell
   $apiKey = Read-Host "OpenAI API key" -MaskInput
   dotnet user-secrets set "OpenAiOptions:ApiKey" $apiKey --project PublicSafetyHub.Host
   Remove-Variable apiKey
   ```

2. In your local copy of [AppHost.cs](PublicSafetyHub.AppHost/AppHost.cs), apply the change below. The empty environment variable overrides User Secrets.
3. Restart Aspire. The embedding job runs at startup and then every four hours.

```diff
-    .WithEnvironment("ArticleEmbeddingOptions__Enabled", "false")
-    .WithEnvironment("OpenAiOptions__ApiKey", "");
+    .WithEnvironment("ArticleEmbeddingOptions__Enabled", "true");
```

Check that your API project has access to the models in [appsettings.json](PublicSafetyHub.Host/appsettings.json). You can override `OpenAiOptions:ChatModel`, `OpenAiOptions:EmbeddingModel` and `OpenAiOptions:ImageModel` in User Secrets.

To leave article embeddings disabled, use `"false"` on the replacement line. If you change the embedding model, keep the output at 1,536 dimensions to match the database column.

## Architecture

The browser talks to a single ASP.NET Core host. The API and background jobs run in the same process. Aspire starts the local dependencies and provides the dashboard.

![PublicSafetyHub application architecture](docs/images/architecture.png)

## Solution Structure

[PublicSafetyHub.slnx](PublicSafetyHub.slnx) groups the web app, backend services, local infrastructure and tests.

```text
PublicSafetyHub.slnx
├── PublicSafetyHub.AppHost         # Aspire orchestration for the host and local containers
├── PublicSafetyHub.Host            # ASP.NET Core API, OpenIddict, DI and Blazor hosting
├── PublicSafetyHub.Blazor          # WebAssembly UI, sign-in flow and API calls
├── PublicSafetyHub.Application     # Use cases, background jobs, validation and chat tools
├── PublicSafetyHub.Core            # Entities, repository contracts and specifications
├── PublicSafetyHub.Data            # EF Core, PostgreSQL, pgvector, queries and migrations
├── PublicSafetyHub.Base            # Base entities, filtering, Unit of Work and result types
├── PublicSafetyHub.AI              # Microsoft Agent Framework, embeddings and image generation
├── PublicSafetyHub.Integration     # RSS, HTML and IMAP clients, OpenSearch document index
├── PublicSafetyHub.Models          # Shared API request and response types
├── PublicSafetyHub.Localization.*  # Client and server localization resources (.resx)
├── PublicSafetyHub.NSwagClient     # Typed C# API client generated from OpenAPI
├── PublicSafetyHub.Mobile          # Placeholder for a mobile client
└── PublicSafetyHub.Test.*          # Unit (xUnit, Moq), integration and Playwright E2E tests
```

[Logging and tracing](docs/logging.md) use Serilog and OpenTelemetry. The Blazor client also supports Grafana Faro.

## How article search works

Open the filter next to the search box. Try a road number like `D1` and then a phrase like `nehoda na dálnici` (motorway accident).

| Mode | How results are ranked |
| --- | --- |
| Full-text | PostgreSQL ranks matches in the title and body using cover density. |
| Semantic | pgvector orders articles by cosine distance from the query embedding. Only articles with embeddings participate. |
| Hybrid | Select both options. Reciprocal Rank Fusion combines the top 100 results from each list using their positions, so the two scores can be on different scales. |

The [article queries](PublicSafetyHub.Data/Repositories/ArticleRepository.cs) run in PostgreSQL. [OpenSearch](PublicSafetyHub.Integration/Repositories/DocumentSearchRepository.cs) handles a separate collection of documents that the chat can search.

## Web sign-in

Users can sign in with an email address and password or through **Google, GitHub, Seznam.cz, Microsoft or Facebook**. The [host](PublicSafetyHub.Host/BuilderExtensions/ExternalAuthServiceCollectionExtension.cs) enables each external provider when its app credentials are configured.

ASP.NET Core Identity manages user accounts. OpenIddict handles the authorization code flow with PKCE.

![Web sign-in and token refresh with PKCE](docs/images/web-sign-in.png)

The [Blazor client](PublicSafetyHub.Blazor/Services/AuthService.cs) keeps the access token in memory. The [host](PublicSafetyHub.Host/Auth/WebSessionHandler.cs) sends a session identifier in a secure, HttpOnly cookie. The refresh token stays on the server, protected by ASP.NET Core Data Protection.

## Tests

Run the unit tests on their own. For integration and end-to-end tests, keep Aspire running and wait for both test databases to be ready.

```sh
dotnet test PublicSafetyHub.Test.Unit
dotnet test PublicSafetyHub.Test.Integration
```

### End-to-end tests with Playwright

The [browser tests](PublicSafetyHub.Test.E2E/Tests) cover the article feed, authentication, chat and cookie preferences. They start a separate Kestrel server at `https://localhost:7202` and use PostgreSQL on port `5434`. Integration tests use port `5433`.

Build the test project and install Chromium before the first run.

```powershell
dotnet build PublicSafetyHub.Test.E2E -c Release
pwsh PublicSafetyHub.Test.E2E/bin/Release/net10.0/playwright.ps1 install chromium
```

Run the suite from the repository root.

```sh
dotnet test PublicSafetyHub.Test.E2E -c Release
```

See the [E2E setup guide](PublicSafetyHub.Test.E2E/README.md) for Windows installation options. [GitHub Actions](.github/workflows/ci.yml) runs all three test suites and checks database migrations.
