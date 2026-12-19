var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddPostgres("postgres").WithDataVolume().AddDatabase("batipass");

var keycloak = builder
    .AddKeycloak("keycloak", 8090)
    .WithDataVolume()
    .WithRealmImport(Path.Combine(builder.AppHostDirectory, "Keycloak"));

var api = builder
    .AddProject<Projects.BatiPass_ApiService>("apiservice")
    .WithReference(database)
    .WithReference(keycloak)
    .WaitFor(database)
    .WaitFor(keycloak);

builder
    .AddProject<Projects.BatiPass_Web>("web", launchProfileName: "https")
    .WithReference(api)
    .WithReference(keycloak)
    .WaitFor(api);

builder.Build().Run();
