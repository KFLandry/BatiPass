using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using BatiPass.Shared;
using Microsoft.AspNetCore.Authentication;

namespace BatiPass.Web;

public sealed class DocumentApi(HttpClient http, ILogger<DocumentApi> logger)
{
    public async Task<(IReadOnlyList<DocumentVigilanceDto> Documents, string? Erreur)> ListerAsync(
        HttpContext context
    )
    {
        var token = await context.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token))
            return ([], "Votre session a expiré. Reconnectez-vous.");

        using var request = new HttpRequestMessage(HttpMethod.Get, "api/documents");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var ct = context.RequestAborted;
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return ([], "Votre session a expiré. Reconnectez-vous.");
            if (response.StatusCode == HttpStatusCode.Forbidden)
                return ([], "Votre compte ne permet pas de consulter ces justificatifs.");
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Lecture des justificatifs refusée par l’API: {StatusCode}",
                    response.StatusCode
                );
                return ([], "Les justificatifs sont momentanément indisponibles.");
            }

            var documents = await response.Content.ReadFromJsonAsync<DocumentVigilanceDto[]>(ct);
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
            logger.LogWarning(ex, "Lecture des justificatifs impossible.");
            return ([], "Les justificatifs sont momentanément indisponibles.");
        }
    }

    public async Task<string?> DeposerAsync(
        HttpContext context,
        string type,
        string reference,
        DateOnly dateEmission,
        DateOnly dateExpiration,
        IFormFile fichier
    )
    {
        var token = await context.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token))
            return "Votre session a expiré. Reconnectez-vous.";
        if (fichier.Length > LimitesDocument.TailleMaximaleFichier)
            return "Le PDF dépasse la taille maximale de 10 Mo.";

        using var contenu = new MultipartFormDataContent();
        contenu.Add(new StringContent(type), "Type");
        contenu.Add(new StringContent(reference), "Reference");
        contenu.Add(
            new StringContent(dateEmission.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            "DateEmission"
        );
        contenu.Add(
            new StringContent(dateExpiration.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            "DateExpiration"
        );
        var fichierContenu = new StreamContent(fichier.OpenReadStream());
        fichierContenu.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        contenu.Add(fichierContenu, "Fichier", "document.pdf");

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/documents")
        {
            Content = contenu,
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var ct = context.RequestAborted;
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
                return null;
            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
                return await response.Content.ReadAsStringAsync(ct);
            if (response.StatusCode == HttpStatusCode.RequestEntityTooLarge)
                return "Le PDF dépasse la taille maximale de 10 Mo.";
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return "Votre session a expiré. Reconnectez-vous.";
            if (response.StatusCode == HttpStatusCode.Forbidden)
                return "Votre compte ne permet pas de déposer un justificatif.";

            logger.LogWarning(
                "Dépôt de justificatif refusé par l’API: {StatusCode}",
                response.StatusCode
            );
            return "Le dépôt est momentanément indisponible.";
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
            logger.LogWarning(ex, "Dépôt de justificatif impossible.");
            return "Le dépôt est momentanément indisponible.";
        }
    }

    public async Task ProxyFichierAsync(HttpContext context, Guid id, bool administration = false)
    {
        var token = await context.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        var route = administration
            ? $"api/admin/documents/{id:D}/fichier"
            : $"api/documents/{id:D}/fichier";
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var ct = context.RequestAborted;
        try
        {
            using var response = await http.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                ct
            );
            if (!response.IsSuccessStatusCode)
            {
                context.Response.StatusCode = (int)response.StatusCode;
                return;
            }

            context.Response.StatusCode = StatusCodes.Status200OK;
            context.Response.ContentType = "application/pdf";
            context.Response.Headers.CacheControl = "private, no-store";
            context.Response.Headers.ContentDisposition =
                $"attachment; filename=\"justificatif-{id:N}.pdf\"";
            await response.Content.CopyToAsync(context.Response.Body, ct);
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
            logger.LogWarning(ex, "Téléchargement de justificatif impossible.");
            if (!context.Response.HasStarted)
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        }
    }
}
