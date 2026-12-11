namespace CoffeeOrderApi;

public sealed class CoffeeMachineException : Exception
{
    public string Reason { get; }

    public CoffeeMachineException(string reason, string message) : base(message)
    {
        Reason = reason;
    }
}