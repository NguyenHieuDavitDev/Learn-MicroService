using Microsoft.Extensions.Configuration;

namespace Shared.Auth;

public sealed class InternalServiceKeyHandler : DelegatingHandler
{
    private readonly string? _key;

    public InternalServiceKeyHandler(IConfiguration configuration) =>
        _key = configuration["INTERNAL_SERVICE_KEY"];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_key))
            request.Headers.TryAddWithoutValidation("X-Internal-Service-Key", _key);
        return base.SendAsync(request, cancellationToken);
    }
}
