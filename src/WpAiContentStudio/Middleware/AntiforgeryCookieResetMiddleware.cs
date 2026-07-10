using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace WpAiContentStudio.Middleware;

public class AntiforgeryCookieResetMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AntiforgeryCookieResetMiddleware> _logger;

    public AntiforgeryCookieResetMiddleware(
        RequestDelegate next,
        ILogger<AntiforgeryCookieResetMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (AntiforgeryValidationException ex)
        {
            await HandleAntiforgeryErrorAsync(context, ex, "Antiforgery token invalid");
        }
        catch (CryptographicException ex)
        {
            await HandleAntiforgeryErrorAsync(context, ex, "Data protection key not available");
        }
    }

    private async Task HandleAntiforgeryErrorAsync(HttpContext context, Exception ex, string reason)
    {
        _logger.LogWarning(ex, "{Reason}; returning 400.", reason);

        if (!context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "text/plain";
            await context.Response.WriteAsync("Request blocked. Please retry.");
        }
    }
}
