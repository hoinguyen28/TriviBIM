namespace BimPlatform.API.Middleware;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class CsrfExemptAttribute : Attribute;
