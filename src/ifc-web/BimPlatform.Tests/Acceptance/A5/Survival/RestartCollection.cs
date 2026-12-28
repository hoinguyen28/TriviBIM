namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>Like <see cref="SurvivalCollection"/> with a second server, so that the starts take half the time.</summary>
[CollectionDefinition(Name)]
public sealed class RestartCollection : ICollectionFixture<ReadingServer>
{
    public const string Name = "A5 restarts";
}
