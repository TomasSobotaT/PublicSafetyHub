var builder = DistributedApplication.CreateBuilder(args);


var postgres = builder.AddPostgres("postgres")
    .WithImage("pgvector/pgvector", "pg18")
    .WithVolume("psh-dev-pg18", "/var/lib/postgresql")
    .WithPgAdmin();

var database = postgres.AddDatabase("pshdb", "PublicSafetyHub");

builder.Build().Run();
