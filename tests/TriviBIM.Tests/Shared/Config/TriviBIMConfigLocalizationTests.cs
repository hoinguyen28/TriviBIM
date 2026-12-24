using System;
using System.Collections.Generic;
using System.IO;
using TriviBIM.Plugin;
using Xunit;

namespace TriviBIM.Tests
{
    public class TriviBIMConfigLocalizationTests : IDisposable
    {
        private readonly string _dir =
            Path.Combine(Path.GetTempPath(), "rvt-l10n-" + Guid.NewGuid().ToString("N"));

        private string Cfg => Path.Combine(_dir, "trivibim.config.json");

        public TriviBIMConfigLocalizationTests()
        {
            Directory.CreateDirectory(_dir);
        }

        public void Dispose()
        {
            try { Directory.Delete(_dir, true); } catch { }
        }

        private static Func<string, string> EnvLookup(Dictionary<string, string> map) =>
            name => map != null && map.TryGetValue(name, out var v) ? v : null;

        [Fact]
        public void UiLanguage_LoadsFromJson()
        {
            File.WriteAllText(Cfg, "{ \"uiLanguage\": \"ja\" }");
            var config = TriviBIMConfig.Load(null, Cfg, EnvLookup(null));
            Assert.Equal("ja", config.UiLanguage);
        }

        [Fact]
        public void UiLanguage_EnvOverridesJson()
        {
            // TRIVIBIM_UI_LANGUAGE is a Revit.exe process env var (Windows user/machine);
            // the MCP client env block reaches the server, not the plugin.
            File.WriteAllText(Cfg, "{ \"uiLanguage\": \"ja\" }");
            var env = new Dictionary<string, string> { [TriviBIMConfig.EnvUiLanguage] = "de" };
            var config = TriviBIMConfig.Load(null, Cfg, EnvLookup(env));
            Assert.Equal("de", config.UiLanguage);
        }

        [Fact]
        public void UiLanguage_AbsentEverywhere_StaysNull()
        {
            var config = TriviBIMConfig.Load(null, Cfg, EnvLookup(null));
            Assert.Null(config.UiLanguage);
        }

        [Fact]
        public void SaveUiLanguage_RoundTripsAndPreservesOtherKeys()
        {
            File.WriteAllText(Cfg, "{ \"enableToast\": false }");
            TriviBIMConfig.SaveUiLanguage("de", Cfg);
            var config = TriviBIMConfig.Load(null, Cfg, EnvLookup(null));
            Assert.Equal("de", config.UiLanguage);
            Assert.False(config.EnableToastOrDefault);
        }

        [Fact]
        public void SaveUiLanguage_Auto_RoundTrips()
        {
            TriviBIMConfig.SaveUiLanguage("auto", Cfg);
            var config = TriviBIMConfig.Load(null, Cfg, EnvLookup(null));
            Assert.Equal("auto", config.UiLanguage);
        }

        // A torn read (another Revit instance mid-write) must never be treated as
        // an empty config — the write would silently drop readOnly and friends.

        private const string TornConfig = "{ \"readOnly\": true, \"uiLanguage\": \"en\"";

        [Fact]
        public void SaveUiLanguage_MalformedConfig_LeavesFileUntouched()
        {
            File.WriteAllText(Cfg, TornConfig);
            TriviBIMConfig.SaveUiLanguage("ja", Cfg);
            Assert.Equal(TornConfig, File.ReadAllText(Cfg));
        }

        [Fact]
        public void SaveEnableToast_MalformedConfig_LeavesFileUntouched()
        {
            File.WriteAllText(Cfg, TornConfig);
            TriviBIMConfig.SaveEnableToast(true, Cfg);
            Assert.Equal(TornConfig, File.ReadAllText(Cfg));
        }

        [Fact]
        public void SavePersistSendCodeBodies_MalformedConfig_LeavesFileUntouched()
        {
            File.WriteAllText(Cfg, TornConfig);
            TriviBIMConfig.SavePersistSendCodeBodies(true, null, Cfg);
            Assert.Equal(TornConfig, File.ReadAllText(Cfg));
        }

        [Fact]
        public void ClearPersistSendCodeBodies_MalformedConfig_LeavesFileUntouched()
        {
            File.WriteAllText(Cfg, TornConfig);
            TriviBIMConfig.ClearPersistSendCodeBodies(Cfg, requireExplicitEnable: true);
            Assert.Equal(TornConfig, File.ReadAllText(Cfg));
        }
    }
}
