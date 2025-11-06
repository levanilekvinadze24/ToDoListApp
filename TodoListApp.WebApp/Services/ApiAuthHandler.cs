// WebApp/Services/ApiAuthHandler.cs
using System.Net.Http.Headers;
using System.Text.RegularExpressions;

namespace TodoListApp.WebApp.Services;

public sealed class ApiAuthHandler : DelegatingHandler
{
    private readonly IConfiguration cfg;
    private readonly ILogger<ApiAuthHandler> log;

    public ApiAuthHandler(IConfiguration cfg, ILogger<ApiAuthHandler> log)
    {
        this.cfg = cfg;
        this.log = log;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var raw = this.cfg["ApiAuth:Bearer"];

        if (!string.IsNullOrWhiteSpace(raw))
        {
            // Trim + მოხსენი შემთხვევითი ბრჭყალები
            var token = raw.Trim().Trim('"', '“', '”', '‘', '’');

            // ამოაგდე zero-width space და control chars
            token = token
                .Replace("\u200B", string.Empty) // zero-width space
                .Replace("\u200C", string.Empty)

                .Replace("\u200D", string.Empty)
                .Replace("\uFEFF", string.Empty);

            // ამოაგდე CR/LF/ტაბი
            token = token.Replace("\r", string.Empty).Replace("\n", string.Empty).Replace("\t", string.Empty);

            // მხოლოდ ASCII? (visible chars 0x20-0x7E)
            var isAscii = Regex.IsMatch(token, @"^[\x20-\x7E]+$");

            if (isAscii)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
            else
            {
                this.log.LogWarning("ApiAuth:Bearer contains non-ASCII characters. Skipping Authorization header.");
            }
        }

        return base.SendAsync(request, cancellationToken);
    }
}
