using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using TriviBIM.Plugin;
using TriviBIM.Server;
using Xunit;

namespace TriviBIM.Tests
{
    /// <summary>
    /// revit_preview_changes is experimental and off by default: it is listed only when the user
    /// turns it on (CLI, env, config file or Settings), even with --toolsets all.
    /// </summary>
    public sealed class PreviewChangesOptInTests
    {
        private const string Tool = "revit_preview_changes";

        private static Func<string, string> EnvLookup(Dictionary<string, string> map) =>
            name => map.TryGetValue(name, out var v) ? v : null;

        private static string[] RegisteredNames(TriviBIMConfig config) =>
            Program.CreateRegisteredTools(ToolsetFilter.Resolve(config), config)
                .Select(tool => tool.ProtocolTool.Name)
                .ToArray();

        private static TriviBIMConfig AllToolsets(bool? enablePreview = null, bool? readOnly = null) => new TriviBIMConfig
        {
            Toolsets = new List<string> { "all" },
            EnablePreviewChanges = enablePreview,
            ReadOnly = readOnly,
        };

        [Fact]
        public void Default_is_off()
        {
            Assert.Equal("TRIVIBIM_ENABLE_PREVIEW_CHANGES", TriviBIMConfig.EnvEnablePreviewChanges);
            Assert.False(new TriviBIMConfig().EnablePreviewChangesOrDefault);
        }

        [Fact]
        public void Tool_is_not_listed_by_default_even_with_all_toolsets()
        {
            Assert.DoesNotContain(Tool, RegisteredNames(new TriviBIMConfig()));
            Assert.DoesNotContain(Tool, RegisteredNames(AllToolsets()));
            Assert.DoesNotContain(Tool, RegisteredNames(AllToolsets(enablePreview: false)));
        }

        [Fact]
        public void Tool_is_listed_when_turned_on()
        {
            var names = RegisteredNames(AllToolsets(enablePreview: true));
            Assert.Contains(Tool, names);
            Assert.Contains("revit_move_elements", names);
        }

        [Fact]
        public void Read_only_still_hides_the_tool_when_turned_on()
        {
            Assert.DoesNotContain(Tool, RegisteredNames(AllToolsets(enablePreview: true, readOnly: true)));
        }

        [Fact]
        public void Switch_hides_only_the_preview_tool()
        {
            var off = RegisteredNames(AllToolsets(enablePreview: false));
            var on = RegisteredNames(AllToolsets(enablePreview: true));
            Assert.Equal(new[] { Tool }, on.Except(off).ToArray());
            Assert.Empty(off.Except(on));
        }

        [Fact]
        public void Json_env_and_cli_turn_it_on_and_off_in_that_order()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, @"{""enablePreviewChanges"":true}");
                Assert.True(TriviBIMConfig.Load(Array.Empty<string>(), path, EnvLookup(new Dictionary<string, string>())).EnablePreviewChangesOrDefault);

                var envOff = EnvLookup(new Dictionary<string, string> { [TriviBIMConfig.EnvEnablePreviewChanges] = "0" });
                Assert.False(TriviBIMConfig.Load(Array.Empty<string>(), path, envOff).EnablePreviewChangesOrDefault);
                Assert.True(TriviBIMConfig.Load(new[] { "--enable-preview-changes" }, path, envOff).EnablePreviewChangesOrDefault);

                var envOn = EnvLookup(new Dictionary<string, string> { [TriviBIMConfig.EnvEnablePreviewChanges] = "1" });
                Assert.False(TriviBIMConfig.Load(new[] { "--disable-preview-changes" }, path, envOn).EnablePreviewChangesOrDefault);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void Non_boolean_config_value_does_not_turn_it_on()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, @"{""enablePreviewChanges"":""true""}");
                var config = TriviBIMConfig.Load(Array.Empty<string>(), path, EnvLookup(new Dictionary<string, string>()));
                Assert.False(config.EnablePreviewChangesOrDefault);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void Fail_closed_config_keeps_it_off()
        {
            var config = TriviBIMConfig.CreateFailClosed("CONFIG_CORRUPT: test");
            Assert.False(config.EnablePreviewChangesOrDefault);
        }

        [Fact]
        public void Settings_apply_saves_the_switch_and_keeps_other_keys()
        {
            var path = Path.Combine(Path.GetTempPath(), "trivibim-preview-optin-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                TriviBIMConfig.SaveEnableToast(true, path);
                var result = TriviBIMConfig.TryApplySettings(new TriviBIMConfig.SettingsPatch { EnablePreviewChanges = true }, path);

                Assert.Contains("enablePreviewChanges", result.Applied);
                Assert.Empty(result.Failed);
                var root = JObject.Parse(File.ReadAllText(path));
                Assert.True(root.Value<bool>("enablePreviewChanges"));
                Assert.True(root.Value<bool>("enableToast"));
                Assert.True(TriviBIMConfig.Load(Array.Empty<string>(), path, EnvLookup(new Dictionary<string, string>())).EnablePreviewChangesOrDefault);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [Fact]
        public void Help_lists_the_switch_and_env_var()
        {
            var method = typeof(Program).GetMethod("PrintHelp", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(method);
            var original = Console.Error;
            var originalOut = Console.Out;
            using var writer = new StringWriter();
            try
            {
                Console.SetError(writer);
                Console.SetOut(writer);
                method.Invoke(null, null);
            }
            finally
            {
                Console.SetError(original);
                Console.SetOut(originalOut);
            }
            var help = writer.ToString();
            Assert.Contains("--enable-preview-changes", help);
            Assert.Contains("--disable-preview-changes", help);
            Assert.Contains(TriviBIMConfig.EnvEnablePreviewChanges, help);
        }

        [Fact]
        public void Description_states_experimental_opt_in_and_limits()
        {
            var tool = Program.CreateRegisteredTools(ToolsetFilter.Resolve(AllToolsets(enablePreview: true)), AllToolsets(enablePreview: true))
                .Single(t => t.ProtocolTool.Name == Tool);
            var description = tool.ProtocolTool.Description;
            Assert.Contains("Experimental", description);
            Assert.Contains("--enable-preview-changes", description);
            Assert.Contains("workshared", description);
        }
    }
}
