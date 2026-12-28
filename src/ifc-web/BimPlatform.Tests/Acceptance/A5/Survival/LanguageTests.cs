using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>Rule 17 on a server whose language writes a decimal comma and another minus sign.</summary>
[Collection(SurvivalCollection.Name)]
public sealed class LanguageTests(ReadingServer server) : SurvivalTest(server)
{
    [Fact, Trait("Rule", "A5.17")]
    public async Task A5_17_Numbers_do_not_depend_on_the_language_of_the_server()
    {
        await Server.KillAsync();
        await Server.StartAsync("sv-SE");
        try
        {
            var model = await Server.NewModelAsync();
            var globalId = IfcFile.NewGlobalId();
            var file = new IfcFile();
            file.Set(file.Element(globalId), "Set", file.Property("Length", "IFCLENGTHMEASURE(-1234567.25)"), file.Property("Real", "IFCREAL(0.5)"),
                file.Property("Integer", "IFCINTEGER(-1234567)"), file.Property("Small", "IFCREAL(2.5E-7)"));

            var content = new VersionContent(model, await model.UploadAndReadAsync(file.Body));

            var values = (await content.PropertiesAsync(globalId)).ToDictionary(p => p.Name, p => p.Value);
            values["Length"].Should().Be("-1234567.25");
            values["Real"].Should().Be("0.5");
            values["Integer"].Should().Be("-1234567");
            double.Parse(values["Small"]!, System.Globalization.CultureInfo.InvariantCulture).Should().Be(2.5E-7);
        }
        finally
        {
            await Server.KillAsync();
        }
    }
}
