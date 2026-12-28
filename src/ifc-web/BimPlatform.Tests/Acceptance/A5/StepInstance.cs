namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>One line of the data section. The arguments are the texts between the commas.</summary>
internal sealed record StepInstance(int Number, string Type, IReadOnlyList<string> Arguments);
