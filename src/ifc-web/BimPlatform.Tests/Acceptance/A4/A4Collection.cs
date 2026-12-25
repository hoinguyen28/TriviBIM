using BimPlatform.Tests.Acceptance.A3;

namespace BimPlatform.Tests.Acceptance.A4;

/// <summary>Most A4 classes share one server; every test makes its own project.</summary>
[CollectionDefinition(Name)]
public sealed class A4Collection : ICollectionFixture<ProjectServer>
{
    public const string Name = "A4 models";
}
