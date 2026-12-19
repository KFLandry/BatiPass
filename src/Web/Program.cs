using BatiPass.Shared;
using BatiPass.Web;
using BatiPass.Web.Components;

var builder = WebApplication.CreateBuilder(args);
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
    options.MultipartBodyLengthLimit = LimitesDocument.TailleMaximaleFichier + 64 * 1024
);
builder.AddServiceDefaults();
builder.AjouterConnexion();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
void ConfigurerApi(HttpClient client)
{
    var apiUrl = builder.Configuration["ApiBaseUrl"]
        ?? (
            builder.Configuration.GetSection("services:apiservice").Exists()
                ? "https+http://apiservice"
                : "http://localhost:5376"
        );
    client.BaseAddress = new Uri(apiUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
}

builder.Services.AddHttpClient<PublicApi>(ConfigurerApi);
builder.Services.AddHttpClient<EntrepriseApi>(ConfigurerApi);
builder.Services.AddHttpClient<DocumentApi>(ConfigurerApi);
builder.Services.AddHttpClient<AdministrationApi>(ConfigurerApi);
builder.Services.AddHttpClient<ChantierApi>(ConfigurerApi);

var app = builder.Build();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapperConnexion();
app.MapStaticAssets();
app.MapperProxyDocuments();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.MapDefaultEndpoints();
app.Run();
