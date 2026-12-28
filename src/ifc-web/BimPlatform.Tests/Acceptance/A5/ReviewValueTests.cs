using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>Rule 17 for the rarer kinds of values that a property can have.</summary>
[Collection(A5Collection.Name)]
public sealed class ReviewValueTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A5.17")]
    [InlineData("IFCCOMPOUNDPLANEANGLEMEASURE((35,41,22,5))")]
    [InlineData("IFCCOMPLEXNUMBER((1.5,2.5))")]
    public async Task A5_17_Value_of_several_numbers_is_not_the_name_of_a_class(string value)
    {
        (await ReadAsync(value)).Value.Should().NotContain("Xbim", "this is a class of the server, not a value of the file");
    }

    [Fact, Trait("Rule", "A5.17")]
    public async Task A5_17_Large_whole_number_does_not_become_another_number()
    {
        (await ReadAsync("IFCINTEGER(9223372036854775808)")).Value.Should().NotBe("0", "the file has another number");
    }

    private async Task<ReadProperty> ReadAsync(string value)
    {
        var (file, wall) = (new IfcFile(), IfcFile.NewGlobalId());
        file.Set(file.Element(wall), "Set", file.Property("Value", value));
        return (await (await VersionContent.ReadAsync(server, file)).PropertiesAsync(wall)).Single();
    }
}
