var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithImage("pgvector/pgvector", "pg18")
    .WithVolume("psh-dev-pg18", "/var/lib/postgresql")
    .WithPgAdmin();

var database = postgres.AddDatabase("pshdb", "PublicSafetyHub");

if (builder.ExecutionContext.IsRunMode)
{
    var testUser = builder.AddParameter("postgres-test-user", "publicsafetyhub");
    var testPassword = builder.AddParameter("postgres-test-password", "publicsafetyhub_dev", secret: true);

    builder.AddPostgres("postgres-test", testUser, testPassword, port: 5433)
        .WithImage("pgvector/pgvector", "pg18")
        .AddDatabase("pshdb-test", "PublicSafetyHub_Test");

    builder.AddPostgres("postgres-e2e", testUser, testPassword, port: 5434)
        .WithImage("pgvector/pgvector", "pg18")
        .AddDatabase("pshdb-e2e", "PublicSafetyHub_E2E");
}

var mailpit = builder.AddContainer("mailpit", "axllent/mailpit", "v1.35.1")
    .WithHttpEndpoint(targetPort: 8025, name: "ui")
    .WithEndpoint(targetPort: 1025, name: "smtp", scheme: "tcp");

var openSearchPassword = builder.AddParameter(
    "opensearch-password",
    new GenerateParameterDefault
    {
        MinLength = 20,
        MinLower = 1,
        MinUpper = 1,
        MinNumeric = 1,
        MinSpecial = 1
    },
    secret: true,
    persist: true);

var openSearch = builder.AddContainer("opensearch", "opensearchproject/opensearch", "2.19.1")
    .WithEnvironment("discovery.type", "single-node")
    .WithEnvironment("OPENSEARCH_INITIAL_ADMIN_PASSWORD", openSearchPassword)
    .WithHttpsEndpoint(targetPort: 9200, name: "https")
    .WithVolume("psh-dev-opensearch", "/usr/share/opensearch/data");

builder.AddContainer("opensearch-dashboards", "opensearchproject/opensearch-dashboards", "2.19.1")
    .WithHttpEndpoint(targetPort: 5601, name: "ui")
    .WithEnvironment("OPENSEARCH_HOSTS", "[\"https://opensearch:9200\"]")
    .WithEnvironment("OPENSEARCH_SSL_VERIFICATIONMODE", "none")
    .WaitFor(openSearch);

var mailpitSmtpPort = mailpit.GetEndpoint("smtp").Property(EndpointProperty.Port);

builder.AddDotnetProject("host", "../PublicSafetyHub.Host/PublicSafetyHub.Host.csproj", options => { options.LaunchProfileName = "https"; })
    .WithEndpoint("https", e => { e.IsProxied = false; e.Port = 7102; })
    .WithEndpoint("http", e => { e.IsProxied = false; e.Port = 5186; })
    .WithReference(database, connectionName: "DefaultConnection")
    .WaitFor(database)
    .WithHttpHealthCheck("/health")
    .WithEnvironment("EmailOptions__Smtp__Enabled", "true")
    .WithEnvironment("EmailOptions__Smtp__Host", "localhost")
    .WithEnvironment("EmailOptions__Smtp__Port", mailpitSmtpPort)
    .WithEnvironment("EmailOptions__Smtp__UseSsl", "false")
    .WithEnvironment("EmailOptions__Smtp__DisableTls", "true")
    .WithEnvironment("EmailOptions__Smtp__FromAddress", "noreply@publicsafetyhub.test")
    .WithEnvironment("OpenSearchOptions__Url", openSearch.GetEndpoint("https"))
    .WithEnvironment("OpenSearchOptions__Username", "admin")
    .WithEnvironment("OpenSearchOptions__Password", openSearchPassword)
    .WithEnvironment("OpenSearchOptions__DocumentsIndex", "chat-documents-local")
    .WithEnvironment("ArmyArticleImportOptions__Enabled", "false")
    .WithEnvironment("PoliceArticleImportOptions__Enabled", "false")
    .WithEnvironment("FirefightersArticleImportOptions__Enabled", "false")
    .WithEnvironment("ArticleEmbeddingOptions__Enabled", "false")
    .WithEnvironment("OpenAiOptions__ApiKey", "");

builder.Build().Run();
