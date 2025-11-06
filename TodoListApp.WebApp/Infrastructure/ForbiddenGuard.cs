// PATH: TodoListApp.WebApp/Infrastructure/ForbiddenGuard.cs
using System;
using System.Net;
using System.Text.Json;

public static class ForbiddenGuard
{
    // Try to read a server message; otherwise fall back to a default text.
    public static async Task<string> GetViewerMessageAsync(HttpResponseMessage resp, string fallback, CancellationToken ct)
    {
        if (resp.StatusCode != HttpStatusCode.Forbidden)
        {
            return string.Empty;
        }

        try
        {
            var json = await resp.Content.ReadAsStringAsync(ct);
            if (!string.IsNullOrWhiteSpace(json))
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("message", out var m))
                {
                    var msg = m.GetString();
                    if (!string.IsNullOrWhiteSpace(msg))
                    {
                        return msg!;
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Preserve cooperative cancellation
            throw;
        }
        catch (JsonException)
        {
            // Response body isn't valid JSON; fall back to default
        }
        catch (NotSupportedException)
        {
            // Unexpected content type/encoding; fall back to default
        }
        catch (ObjectDisposedException)
        {
            // Response content disposed; fall back to default
        }

        return fallback;
    }
}
