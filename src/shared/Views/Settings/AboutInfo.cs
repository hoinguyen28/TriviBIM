using System;
using System.Reflection;

namespace TriviBIM.Plugin.Views.Settings
{
    public sealed class AboutInfo
    {
        public string ProductName { get; set; }
        public string PluginInformationalVersion { get; set; }
        public string RevitYear { get; set; }
        public string LicenseId { get; set; }
        public string LicenseSourceUrl { get; set; }
        public string RepositoryUrl { get; set; }
        public string Author { get; set; }
        public string Copyright { get; set; }
    }

    public static class AboutInfoProvider
    {
        // Apache-2.0 attribution: TriviBIM is a modified copy of this release.
        private const string UpstreamRepositoryUrl = "https://github.com/bimwright/rvt-mcp";
        private const string UpstreamTag = "v2.6.1";

        public static AboutInfo Create(Assembly assembly, string revitYear)
        {
            assembly = assembly ?? typeof(AboutInfoProvider).Assembly;
            var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (string.IsNullOrWhiteSpace(version))
                version = assembly.GetName().Version?.ToString() ?? "0.0.0";

            return new AboutInfo
            {
                ProductName = "TriviBIM",
                PluginInformationalVersion = version,
                RevitYear = revitYear ?? "-",
                LicenseId = "Apache-2.0",
                LicenseSourceUrl = UpstreamRepositoryUrl + "/blob/" + UpstreamTag + "/LICENSE",
                RepositoryUrl = UpstreamRepositoryUrl,
                Author = "Hoi, based on rvt-mcp by Khoa Le",
                Copyright = "Copyright 2026 Khoa Le",
            };
        }
    }

    public static class LicenseProvider
    {
        public const string ResourceName = "TriviBIM.LICENSE";

        public static string Load(Assembly assembly)
        {
            assembly = assembly ?? typeof(LicenseProvider).Assembly;
            using (var stream = assembly.GetManifestResourceStream(ResourceName))
            {
                if (stream == null) return null;
                using (var reader = new System.IO.StreamReader(stream))
                    return reader.ReadToEnd();
            }
        }
    }
}
