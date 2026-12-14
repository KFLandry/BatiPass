using BatiPass.ApiService;
using BatiPass.Shared;
using FluentValidation;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddScoped<IValidator<SimulationFacture>, SimulationValidator>();

var app = builder.Build();
app.MapDefaultEndpoints();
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
