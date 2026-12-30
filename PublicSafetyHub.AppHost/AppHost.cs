var builder = DistributedApplication.CreateBuilder(args);


var postgres = builder.AddPostgres("postgres")
    .WithImage("pgvector/pgvector", "pg18")
    .WithVolume("psh-dev-pg18", "/var/lib/postgresql")
    .WithPgAdmin();

var database = postgres.AddDatabase("pshdb", "PublicSafetyHub");

builder.AddDotnetProject("host", "../PublicSafetyHub.Host/PublicSafetyHub.Host.csproj", options => { options.LaunchProfileName = "https"; })
    .WithEndpoint("https", e => { e.IsProxied = false; e.Port = 7102; })
    .WithEndpoint("http", e => { e.IsProxied = false; e.Port = 5186; })
    .WithReference(database, connectionName: "DefaultConnection")
    .WaitFor(database)
    .WithHttpHealthCheck("/health")
    .WithEnvironment("EmailOptions__Smtp__Enabled", "false")
    .WithEnvironment("ArmyArticleImportOptions__Enabled", "false")
    .WithEnvironment("PoliceArticleImportOptions__Enabled", "false")
    .WithEnvironment("FirefightersArticleImportOptions__Enabled", "false")
    .WithEnvironment("ArticleEmbeddingOptions__Enabled", "false")
    .WithEnvironment("OpenAiOptions__ApiKey", "");

builder.Build().Run();
