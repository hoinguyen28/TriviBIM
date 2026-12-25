namespace BimPlatform.API.Middleware;

/// <summary>Marks the endpoint that answers 404 for every unknown address, so that no check answers first.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class UnknownAddressAttribute : Attribute;
