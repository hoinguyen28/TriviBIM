using BimPlatform.Domain.Entities;
using FluentAssertions;

namespace BimPlatform.Tests.Unit;

public sealed class ModelNameKeyTests
{
    [Fact]
    public void Both_unicode_spellings_of_an_accented_letter_are_the_same_name()
        => Model.Normalize("Kie\u0302\u0301n tru\u0301c").Should().Be(Model.Normalize("KI\u1EBEN TR\u00DAC"));
}
