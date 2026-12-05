using System.Diagnostics;
using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Batazo.Api.Security;

public static class RateLimitPolicies
{
    public const string AuthLogin = "auth-login";
    public const string AuthRegister = "auth-register";
    public const string AuthPasswordReset = "auth-password-reset";
    public const string PoolJoin = "pool-join";

    public static IServiceCollection AddBatazoRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(AuthLogin, context => CreateFixedWindow(
                context, permitLimit: 10, window: TimeSpan.FromMinutes(1)));

            options.AddPolicy(AuthRegister, context => CreateFixedWindow(
                context, permitLimit: 5, window: TimeSpan.FromMinutes(15)));

            options.AddPolicy(AuthPasswordReset, context => CreateFixedWindow(
                context, permitLimit: 5, window: TimeSpan.FromMinutes(15)));

            options.AddPolicy(PoolJoin, context => CreateFixedWindow(
                context, permitLimit: 10, window: TimeSpan.FromMinutes(15)));

            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }

                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Too Many Requests",
                    Detail = "Demasiadas solicitudes. Inténtalo de nuevo en unos minutos.",
                };
                problem.Extensions["code"] = "rate-limit.exceeded";
                problem.Extensions["traceId"] = Activity.Current?.Id
                    ?? context.HttpContext.TraceIdentifier;

                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await context.HttpContext.Response.WriteAsJsonAsync(
                    problem,
                    options: null,
                    contentType: "application/problem+json; charset=utf-8",
                    cancellationToken);
            };
        });

        return services;
    }

    private static RateLimitPartition<string> CreateFixedWindow(
        HttpContext context,
        int permitLimit,
        TimeSpan window)
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = window,
            QueueLimit = 0,
            AutoReplenishment = true,
        });
    }
}
