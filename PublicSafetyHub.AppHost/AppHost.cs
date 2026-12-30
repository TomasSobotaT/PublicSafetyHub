var builder = DistributedApplication.CreateBuilder(args);


var postgres = builder.AddPostgres("postgres")
    .WithImage("pgvector/pgvector", "pg18")
    .WithVolume("psh-dev-pg18", "/var/lib/postgresql")
    .WithPgAdmin();

var database = postgres.AddDatabase("pshdb", "PublicSafetyHub");

var mailpit = builder.AddContainer("mailpit", "axllent/mailpit", "v1.35.1")
    .WithHttpEndpoint(targetPort: 8025, name: "ui")
    .WithEndpoint(targetPort: 1025, name: "smtp", scheme: "tcp");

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
    .WithEnvironment("ArmyArticleImportOptions__Enabled", "false")
    .WithEnvironment("PoliceArticleImportOptions__Enabled", "false")
    .WithEnvironment("FirefightersArticleImportOptions__Enabled", "false")
    .WithEnvironment("ArticleEmbeddingOptions__Enabled", "false")
    .WithEnvironment("OpenAiOptions__ApiKey", "");

builder.Build().Run();
