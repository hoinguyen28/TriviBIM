namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>These classes run one after the other: each of them stops the server or its reading.</summary>
[CollectionDefinition(Name)]
public sealed class SurvivalCollection : ICollectionFixture<ReadingServer>
{
    public const string Name = "A5 survival";
}
