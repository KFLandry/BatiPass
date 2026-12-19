using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using BatiPass.Shared;
using Microsoft.AspNetCore.Authentication;

namespace BatiPass.Web;

public sealed class EntrepriseApi(HttpClient http, ILogger<EntrepriseApi> logger)
{
    public async Task<(FicheEntreprise? Fiche, string? Erreur)> EnvoyerAsync(
        HttpContext context,
        IdentiteEntreprise? saisie = null
    )
    {
        const string connexion =
            "Votre session a expiré. Reconnectez-vous pour consulter votre fiche.";
        const string indisponible =
            "La fiche est momentanément indisponible. Réessayez dans quelques instants.";
        var token = await context.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token))
            return (null, connexion);

        using var request = new HttpRequestMessage(
            saisie is null ? HttpMethod.Get : HttpMethod.Put,
            "api/entreprise/moi"
        );
        if (saisie is not null)
            request.Content = JsonContent.Create(saisie);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var ct = context.RequestAborted;
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (
                saisie is not null
                && response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict
            )
                return (null, await response.Content.ReadFromJsonAsync<string>(ct) ?? indisponible);
            if (saisie is null && response.StatusCode == HttpStatusCode.NotFound)
                return (null, null);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return (null, connexion);
            if (response.StatusCode == HttpStatusCode.Forbidden)
                return (null, "Votre compte ne permet pas de consulter cette fiche.");

            response.EnsureSuccessStatusCode();
            var fiche = await response.Content.ReadFromJsonAsync<FicheEntreprise>(ct);
            return fiche is null ? (null, indisponible) : (fiche, null);
        }
        catch (Exception ex)
            when (!ct.IsCancellationRequested
                && ex
                    is HttpRequestException
                        or OperationCanceledException
                        or JsonException
                        or Polly.Timeout.TimeoutRejectedException
                        or Polly.CircuitBreaker.BrokenCircuitException
            )
        {
            logger.LogWarning(ex, "Accès à la fiche entreprise impossible.");
            return (null, indisponible);
        }
    }
}
