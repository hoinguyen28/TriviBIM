namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>All A3 classes share one server; every test makes its own projects.</summary>
[CollectionDefinition(Name)]
public sealed class A3Collection : ICollectionFixture<ProjectServer>
{
    public const string Name = "A3 projects";
}
