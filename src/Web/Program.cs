using BatiPass.Web;
using BatiPass.Web.Components;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.AjouterConnexion();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddHttpClient<PublicApi>(client =>
{
    var apiUrl = builder.Configuration["ApiBaseUrl"]
        ?? (
            builder.Configuration.GetSection("services:apiservice").Exists()
                ? "https+http://apiservice"
                : "http://localhost:5376"
        );
    client.BaseAddress = new Uri(apiUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

var app = builder.Build();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapperConnexion();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.MapDefaultEndpoints();
app.Run();
