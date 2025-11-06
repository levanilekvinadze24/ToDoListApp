using System.Net.Http.Headers;

namespace TodoListApp.WebApp.Services
{
    public sealed class AuthDelegatingHandler : DelegatingHandler
    {
        public const string ApiTokenCookieName = "WebApp.Jwt";

        private readonly IHttpContextAccessor accessor;

        public AuthDelegatingHandler(IHttpContextAccessor accessor) => this.accessor = accessor;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var jwt = this.accessor.HttpContext?.Request.Cookies[ApiTokenCookieName];
            if (!string.IsNullOrWhiteSpace(jwt))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
            }

            return base.SendAsync(request, cancellationToken);
        }
    }
}
