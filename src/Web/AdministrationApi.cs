using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using BatiPass.Shared;
using Microsoft.AspNetCore.Authentication;

namespace BatiPass.Web;

public sealed class AdministrationApi(HttpClient http, ILogger<AdministrationApi> logger)
{
    public async Task<(IReadOnlyList<DocumentAdminDto> Documents, string? Erreur)> ListerAsync(
        HttpContext context
    )
    {
        var token = await context.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token))
            return ([], "Votre session a expiré. Reconnectez-vous.");

        using var request = new HttpRequestMessage(HttpMethod.Get, "api/admin/dossiers");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var ct = context.RequestAborted;
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return ([], "Votre session a expiré. Reconnectez-vous.");
            if (response.StatusCode == HttpStatusCode.Forbidden)
                return ([], "Votre compte ne permet pas de consulter la file de validation.");
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Lecture des dossiers refusée par l’API: {StatusCode}",
                    response.StatusCode
                );
                return ([], "La file de validation est momentanément indisponible.");
            }

            var documents = await response.Content.ReadFromJsonAsync<DocumentAdminDto[]>(ct);
            return (documents ?? [], null);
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
            logger.LogWarning(ex, "Lecture des dossiers de validation impossible.");
            return ([], "La file de validation est momentanément indisponible.");
        }
    }

    public async Task<string?> DeciderAsync(
        HttpContext context,
        Guid id,
        DecisionDocumentDto decision
    )
    {
        var token = await context.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token))
            return "Votre session a expiré. Reconnectez-vous.";

        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"api/admin/documents/{id:D}/decision"
        )
        {
            Content = JsonContent.Create(decision),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var ct = context.RequestAborted;
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
                return null;
            if (response.StatusCode == HttpStatusCode.BadRequest)
                return await response.Content.ReadAsStringAsync(ct);
            if (response.StatusCode == HttpStatusCode.Conflict)
                return "Cette pièce a déjà été examinée.";
            if (response.StatusCode == HttpStatusCode.NotFound)
                return "Cette pièce n’est plus disponible.";
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return "Votre session a expiré. Reconnectez-vous.";
            if (response.StatusCode == HttpStatusCode.Forbidden)
                return "Votre compte ne permet pas de décider sur cette pièce.";

            logger.LogWarning("Décision refusée par l’API: {StatusCode}", response.StatusCode);
            return "La décision est momentanément indisponible.";
        }
        catch (Exception ex)
            when (!ct.IsCancellationRequested
                && ex
                    is HttpRequestException
                        or OperationCanceledException
                        or Polly.Timeout.TimeoutRejectedException
                        or Polly.CircuitBreaker.BrokenCircuitException
            )
        {
            logger.LogWarning(ex, "Décision sur un justificatif impossible.");
            return "La décision est momentanément indisponible.";
        }
    }
}
