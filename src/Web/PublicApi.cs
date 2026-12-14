using BatiPass.Shared;

namespace BatiPass.Web;

public sealed class PublicApi(HttpClient http)
{
    public Task<Regle[]?> ReglesAsync() => http.GetFromJsonAsync<Regle[]>("api/public/regles");

    public async Task<(Rapport? Rapport, string[] Erreurs)> SimulerAsync(SimulationFacture facture)
    {
        using var response = await http.PostAsJsonAsync("api/public/simuler-facture", facture);
        if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
            return (null, problem!.Errors.Values.SelectMany(messages => messages).ToArray());
        }
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Rapport>(), []);
    }
}
