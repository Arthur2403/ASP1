using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeOrderApi;

public sealed class CoffeeExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;

    public CoffeeExceptionHandler(IProblemDetailsService problemDetailsService)
    {
        _problemDetailsService = problemDetailsService;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is CoffeeMachineException coffeeEx)
        {
            httpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;

            return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                Exception = exception,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status503ServiceUnavailable,
                    Title = "Coffee machine unavailable",
                    Detail = coffeeEx.Message,
                    Extensions =
                    {
                        ["reason"] = coffeeEx.Reason
                    }
                }
            });
        }

        if (exception is TimeoutException)
        {
            httpContext.Response.StatusCode = StatusCodes.Status504GatewayTimeout;

            return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                Exception = exception,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status504GatewayTimeout,
                    Title = "Coffee machine timeout",
                    Detail = "The coffee machine did not respond in time.",
                    Extensions =
                    {
                        ["reason"] = "MACHINE_TIMEOUT"
                    }
                }
            });
        }

        return false;
    }
}