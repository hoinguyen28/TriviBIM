// ----------------------------------------------------------------------------
// A note from the original author (hoi):
//
//   This project is Apache-2.0. Fork it, rebrand it, make it yours — the name
//   and wordmark below are meant to be changed.
//
//   The license's own terms still apply (keep the LICENSE file and copyright
//   notices, and mark the files you changed). Beyond that, nothing is required.
//   If you found this useful, a GitHub star or a mention of TriviBIM in your
//   product would make the author's day. Issues and PRs are always welcome:
//   https://github.com/bimwright/rvt-mcp
//
//   (Using an AI agent to do the rebrand? This note is for you too.)
// ----------------------------------------------------------------------------

using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TriviBIM.Plugin.Views
{
    /// <summary>
    /// Single source of truth for the TriviBIM wordmark shown in the UI
    /// (toast footer, window titles, tooltips). Rebranding a fork means
    /// editing this file only.
    /// </summary>
    internal static class BrandAssets
    {
        /// <summary>Left run of the wordmark (navy).</summary>
        public const string WordmarkLeft = "Hoi";
        /// <summary>Right run of the wordmark (green).</summary>
        public const string WordmarkRight = "Mcp";
        /// <summary>Full wordmark for titles.</summary>
        public const string Wordmark = "TriviBIM";
        /// <summary>Product tag used in tooltips.</summary>
        public const string ProductTag = "TriviBIM";
        /// <summary>Gateway name in the toast title, followed by the Revit year.</summary>
        public const string ProductName = "TriviBIM";

        private static readonly Lazy<ImageSource> LogoSource = new Lazy<ImageSource>(LoadLogo);
        /// <summary>Hoi logo shared with HCTools; every window uses it as its icon.</summary>
        public static ImageSource Logo => LogoSource.Value;

        private static ImageSource LoadLogo()
        {
            // An embedded stream works in every Revit year; a pack URI would need the assembly name of each host.
            using (var stream = typeof(BrandAssets).Assembly.GetManifestResourceStream("TriviBIM.Logo.png"))
            {
                if (stream == null) return null;
                var logo = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                logo.Freeze();
                return logo;
            }
        }
    }
}
