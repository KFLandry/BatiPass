using BatiPass.ApiService;
using BatiPass.ApiService.Data;
using BatiPass.Shared;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
    options.MultipartBodyLengthLimit = LimitesDocument.TailleMaximaleFichier + 64 * 1024
);
builder.AddServiceDefaults();
builder.AjouterAuthentificationApi();
builder.Services.AddScoped<IValidator<SimulationFacture>, SimulationValidator>();
builder.Services.AddSingleton(new DocumentStorage(builder.Configuration));

var connectionString = builder.Configuration.GetConnectionString("batipass");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddDbContext<BatiPassDbContext>(options =>
        options.UseNpgsql(connectionString)
    );
}

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapperEntreprise();
app.MapperDocuments();
app.MapperChantiers();
app.MapperAdministration();
app.MapDefaultEndpoints();

if (string.IsNullOrWhiteSpace(connectionString))
{
    app.Logger.LogInformation(
        "No batipass database connection string is configured; database migrations are skipped."
    );
}
else
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<BatiPassDbContext>();
    await dbContext.Database.MigrateAsync();
    if (app.Environment.IsDevelopment())
    {
        await DocumentsDemo.InitialiserAsync(
            dbContext,
            scope.ServiceProvider.GetRequiredService<DocumentStorage>(),
            Path.Combine(app.Environment.ContentRootPath, "..", "..", "docs"),
            app.Lifetime.ApplicationStopping
        );
    }
}

var api = app.MapGroup("/api/public");
api.MapGet("/regles", () => AuditFacture.Regles);
api.MapPost(
    "/simuler-facture",
    async (
        SimulationFacture facture,
        IValidator<SimulationFacture> validator,
        CancellationToken ct
    ) =>
    {
        var validation = await validator.ValidateAsync(facture, ct);
        if (!validation.IsValid)
            return Results.ValidationProblem(validation.ToDictionary());
        return Results.Ok(AuditFacture.Simuler(facture));
    }
);
app.Run();
