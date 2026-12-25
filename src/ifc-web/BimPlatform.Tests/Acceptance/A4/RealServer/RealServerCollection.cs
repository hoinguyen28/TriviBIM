namespace BimPlatform.Tests.Acceptance.A4.RealServer;

[CollectionDefinition(Name)]
public sealed class RealServerCollection : ICollectionFixture<RealServerFixture>
{
    public const string Name = "A4 real server";
}
