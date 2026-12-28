using BimPlatform.Tests.Acceptance.A3;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>The classes about what is read share one server; every test makes its own project.</summary>
[CollectionDefinition(Name)]
public sealed class A5Collection : ICollectionFixture<ProjectServer>
{
    public const string Name = "A5 reading";
}
