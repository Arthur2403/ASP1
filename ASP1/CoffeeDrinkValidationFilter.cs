namespace ASP1.ASP1;

public sealed class CoffeeDrinkValidationFilter : IEndpointFilter
{
    private static readonly HashSet<string> AllowedDrinks = new(StringComparer.OrdinalIgnoreCase)
    {
        "latte",
        "cappuccino",
        "espresso"
    };

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<OrderRequest>().FirstOrDefault();
        var drink = request?.Drink?.Trim();

        if (string.IsNullOrWhiteSpace(drink) || !AllowedDrinks.Contains(drink))
        {
            var errors = new Dictionary<string, string[]>
            {
                [nameof(OrderRequest.Drink)] = ["Allowed drinks are: latte, cappuccino, espresso."]
            };

            return Results.ValidationProblem(
                errors: errors,
                detail: "Invalid coffee drink type.",
                extensions: new Dictionary<string, object?>
                {
                    ["reason"] = "INVALID_DRINK_TYPE"
                });
        }

        return await next(context);
    }
}