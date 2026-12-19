using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using BatiPass.Shared;
using Microsoft.AspNetCore.Authentication;

namespace BatiPass.Web;

public sealed class ChantierApi(HttpClient http, ILogger<ChantierApi> logger)
{
    public async Task<(IReadOnlyList<ChantierDto> Chantiers, string? Erreur)> ListerAsync(
        HttpContext context
    )
    {
        var token = await context.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token))
            return ([], "Votre session a expiré. Reconnectez-vous.");

        using var request = new HttpRequestMessage(HttpMethod.Get, "api/chantiers");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var ct = context.RequestAborted;
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return ([], "Votre session a expiré. Reconnectez-vous.");
            if (response.StatusCode == HttpStatusCode.Forbidden)
                return ([], "Votre compte ne permet pas de consulter les chantiers.");
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Lecture des chantiers refusée par l’API: {StatusCode}",
                    response.StatusCode
                );
                return ([], "Les chantiers sont momentanément indisponibles.");
            }

            return (await response.Content.ReadFromJsonAsync<ChantierDto[]>(ct) ?? [], null);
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
            logger.LogWarning(ex, "Lecture des chantiers impossible.");
            return ([], "Les chantiers sont momentanément indisponibles.");
        }
    }

    public async Task<(ChantierDto? Chantier, string? Erreur)> LireAsync(
        HttpContext context,
        Guid id
    )
    {
        var token = await context.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token))
            return (null, "Votre session a expiré. Reconnectez-vous.");

        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/chantiers/{id:D}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var ct = context.RequestAborted;
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return (null, "Ce chantier n’est pas accessible.");
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return (null, "Votre session a expiré. Reconnectez-vous.");
            if (response.StatusCode == HttpStatusCode.Forbidden)
                return (null, "Votre compte ne permet pas de consulter ce chantier.");
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Lecture d’un chantier refusée par l’API: {StatusCode}",
                    response.StatusCode
                );
                return (null, "Ce chantier est momentanément indisponible.");
            }

            return (await response.Content.ReadFromJsonAsync<ChantierDto>(ct), null);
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
            logger.LogWarning(ex, "Lecture d’un chantier impossible.");
            return (null, "Ce chantier est momentanément indisponible.");
        }
    }

    public Task<HttpResponseMessage> CreerAsync(HttpContext context, ChantierSaisie saisie) =>
        EnvoyerAsync(context, HttpMethod.Post, "api/chantiers", saisie);

    public Task<HttpResponseMessage> ModifierAsync(
        HttpContext context,
        Guid id,
        ChantierSaisie saisie
    ) => EnvoyerAsync(context, HttpMethod.Put, $"api/chantiers/{id:D}", saisie);

    public async Task<string> MessageErreurAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
            return await response.Content.ReadAsStringAsync(ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return "Ce chantier n’est pas accessible.";
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return "Votre session a expiré. Reconnectez-vous.";
        if (response.StatusCode == HttpStatusCode.Forbidden)
            return "Votre compte ne permet pas de modifier ce chantier.";

        logger.LogWarning("Enregistrement de chantier refusé: {StatusCode}", response.StatusCode);
        return "Le chantier est momentanément indisponible.";
    }

    public Task<HttpResponseMessage> HistoriqueAsync(HttpContext context, Guid id) =>
        EnvoyerAsync(context, HttpMethod.Get, $"api/chantiers/{id:D}/factures", null);

    public Task<HttpResponseMessage> SyntheseAsync(HttpContext context, Guid id) =>
        EnvoyerAsync(context, HttpMethod.Get, $"api/chantiers/{id:D}/synthese", null);

    public Task<HttpResponseMessage> AuditerAsync(
        HttpContext context,
        Guid id,
        SituationSaisie saisie
    ) => EnvoyerAsync(context, HttpMethod.Post, $"api/chantiers/{id:D}/factures/auditer", saisie);

    private async Task<HttpResponseMessage> EnvoyerAsync(
        HttpContext context,
        HttpMethod methode,
        string route,
        object? saisie
    )
    {
        var token = await context.GetTokenAsync("access_token");
        if (string.IsNullOrWhiteSpace(token))
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);

        using var request = new HttpRequestMessage(methode, route)
        {
            Content = saisie is null ? null : JsonContent.Create(saisie),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var ct = context.RequestAborted;
        try
        {
            return await http.SendAsync(request, ct);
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
            logger.LogWarning(ex, "Enregistrement de chantier impossible.");
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        }
    }
}
