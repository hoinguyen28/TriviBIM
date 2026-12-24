using TriviBIM.Plugin.Views.Settings;
using Xunit;

namespace TriviBIM.Tests
{
    public sealed class AboutInfoTests
    {
        [Fact]
        public void AboutInfoUsesHostYearAndProductMetadata()
        {
            var info = AboutInfoProvider.Create(typeof(AboutInfoTests).Assembly, "2027");
            Assert.Equal("TriviBIM", info.ProductName);
            Assert.Equal("2027", info.RevitYear);
            Assert.Equal("Apache-2.0", info.LicenseId);
            // Apache-2.0: the original author and source stay visible in About.
            Assert.Contains("Khoa Le", info.Author);
            Assert.Equal("Copyright 2026 Khoa Le", info.Copyright);
            Assert.Equal("https://github.com/bimwright/rvt-mcp", info.RepositoryUrl);
            Assert.Equal("https://github.com/bimwright/rvt-mcp/blob/v2.6.1/LICENSE", info.LicenseSourceUrl);
        }
    }
}
