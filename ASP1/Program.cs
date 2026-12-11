using CoffeeOrderApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<CoffeeExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();

app.MapPost("/order", (OrderRequest request) =>
{
    var drink = request.Drink!.Trim().ToLowerInvariant();

    if (drink == "espresso" && Random.Shared.Next(0, 4) == 0)
    {
        throw new CoffeeMachineException("OUT_OF_WATER", "Water tank is empty.");
    }

    if (drink == "latte" && Random.Shared.Next(0, 5) == 0)
    {
        throw new TimeoutException();
    }

    return Results.Ok(new
    {
        status = "CREATED",
        drink,
        message = $"Order for {drink} is being prepared."
    });
})
.AddEndpointFilter<CoffeeDrinkValidationFilter>();

app.Run();