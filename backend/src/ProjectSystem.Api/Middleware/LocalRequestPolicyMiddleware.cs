using System.Net;

namespace ProjectSystem.Api.Middleware;

public sealed class LocalRequestPolicyMiddleware(
    RequestDelegate next,
    IConfiguration configuration)
{
    private readonly HashSet<string> allowedOrigins = new(
        configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [],
        StringComparer.OrdinalIgnoreCase);

    public async Task InvokeAsync(HttpContext context)
    {
        if (!IsLoopbackHost(context.Request.Host.Host))
        {
            await WriteProblemAsync(
                context,
                StatusCodes.Status400BadRequest,
                "Untrusted host",
                "Requests must use a loopback host.",
                "untrusted_host");
            return;
        }

        var origin = context.Request.Headers.Origin.ToString();
        if (!string.IsNullOrEmpty(origin) && !allowedOrigins.Contains(origin))
        {
            await WriteProblemAsync(
                context,
                StatusCodes.Status403Forbidden,
                "Untrusted origin",
                "The request origin is not allowed.",
                "untrusted_origin");
            return;
        }

        await next(context);
    }

    private static bool IsLoopbackHost(string host) =>
        string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
        || (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address));

    private static async Task WriteProblemAsync(
        HttpContext context,
        int statusCode,
        string title,
        string detail,
        string code)
    {
        await TypedResults.Problem(
            title: title,
            detail: detail,
            statusCode: statusCode,
            extensions: new Dictionary<string, object?> { ["code"] = code })
            .ExecuteAsync(context);
    }
}
