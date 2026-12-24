using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Newtonsoft.Json;
using TriviBIM.Plugin;
using Xunit;

namespace TriviBIM.Tests
{
    // Health_reports_config_corrupt_when_server_config_is_corrupt swaps ServerState.Config.
    [Collection("ServerStateConfig")]
    public class TriviBIMConfigTests
    {
        private static System.Func<string, string> EnvLookup(Dictionary<string, string> map) =>
            name => map.TryGetValue(name, out var v) ? v : null;

        // --- ParseBool -----------------------------------------------------

        [Theory]
        [InlineData("1", true)]
        [InlineData("true", true)]
        [InlineData("TRUE", true)]
        [InlineData("yes", true)]
        [InlineData("0", false)]
        [InlineData("false", false)]
        [InlineData("FALSE", false)]
        [InlineData("no", false)]
        public void ParseBool_RecognizedValues_ReturnExpected(string input, bool expected)
        {
            Assert.Equal(expected, TriviBIMConfig.ParseBool(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("garbage")]
        [InlineData("2")]
        public void ParseBool_UnrecognizedValues_ReturnNull(string input)
        {
            Assert.Null(TriviBIMConfig.ParseBool(input));
        }

        // --- ParseCsv ------------------------------------------------------

        [Fact]
        public void ParseCsv_SimpleList_Split()
        {
            var result = TriviBIMConfig.ParseCsv("query,create,view");
            Assert.Equal(new[] { "query", "create", "view" }, result);
        }

        [Fact]
        public void ParseCsv_TrimsWhitespaceAndDropsEmpties()
        {
            var result = TriviBIMConfig.ParseCsv(" query ,, view ,");
            Assert.Equal(new[] { "query", "view" }, result);
        }

        // --- ApplyCliArgs --------------------------------------------------

        [Fact]
        public void ApplyCliArgs_StringArgConsumesNext()
        {
            var config = new TriviBIMConfig();
            TriviBIMConfig.ApplyCliArgs(config, new[] { "--target", "2025" });
            Assert.Equal("2025", config.Target);
        }

        [Fact]
        public void ApplyCliArgs_ToolsetsParsedAsCsv()
        {
            var config = new TriviBIMConfig();
            TriviBIMConfig.ApplyCliArgs(config, new[] { "--toolsets", "query,view" });
            Assert.Equal(new[] { "query", "view" }, config.Toolsets);
        }

        [Fact]
        public void ApplyCliArgs_BooleanFlagsSetTrue()
        {
            var config = new TriviBIMConfig();
            TriviBIMConfig.ApplyCliArgs(config,
                new[]
                {
                    "--read-only",
                    "--allow-lan-bind",
                    "--enable-toolbaker",
                    "--enable-adaptive-bake",
                    "--cache-send-code-bodies",
                });
            Assert.True(config.ReadOnly);
            Assert.True(config.AllowLanBind);
            Assert.True(config.EnableToolbaker);
            Assert.True(config.EnableAdaptiveBake);
            Assert.True(config.CacheSendCodeBodies);
        }

        [Fact]
        public void User_skills_default_on_and_turn_off_from_cli_env_or_json()
        {
            Assert.True(new TriviBIMConfig().EnableUserSkillsOrDefault);

            var cli = new TriviBIMConfig();
            TriviBIMConfig.ApplyCliArgs(cli, new[] { "--disable-user-skills" });
            Assert.False(cli.EnableUserSkillsOrDefault);
            TriviBIMConfig.ApplyCliArgs(cli, new[] { "--enable-user-skills" });
            Assert.True(cli.EnableUserSkillsOrDefault);

            var env = new TriviBIMConfig();
            TriviBIMConfig.ApplyEnvVars(env, name => name == TriviBIMConfig.EnvEnableUserSkills ? "0" : null, null, allowPersistenceWriteBack: false);
            Assert.False(env.EnableUserSkillsOrDefault);

            var json = JsonConvert.DeserializeObject<TriviBIMConfig>("{\"enableUserSkills\": false}")!;
            Assert.False(json.EnableUserSkillsOrDefault);
        }

        [Fact]
        public void ApplyCliArgs_DisableToolbakerSetsFalse()
        {
            var config = new TriviBIMConfig();
            TriviBIMConfig.ApplyCliArgs(config, new[] { "--disable-toolbaker" });
            Assert.False(config.EnableToolbaker);
        }

        [Fact]
        public void ApplyCliArgs_AdaptiveBakeDisableFlagsSetFalse()
        {
            var config = new TriviBIMConfig
            {
                EnableAdaptiveBake = true,
                CacheSendCodeBodies = true,
            };
            TriviBIMConfig.ApplyCliArgs(config, new[] { "--disable-adaptive-bake", "--no-cache-send-code-bodies" });
            Assert.False(config.EnableAdaptiveBake);
            Assert.False(config.CacheSendCodeBodies);
        }

        [Fact]
        public void ApplyCliArgs_UnknownFlagsIgnored()
        {
            var config = new TriviBIMConfig();
            TriviBIMConfig.ApplyCliArgs(config, new[] { "--weird-flag", "positional" });
            Assert.Null(config.Target);
            Assert.Null(config.ReadOnly);
        }

        // --- ApplyEnvVars --------------------------------------------------

        [Fact]
        public void ApplyEnvVars_AllFieldsPopulated()
        {
            var config = new TriviBIMConfig();
            TriviBIMConfig.ApplyEnvVars(config, EnvLookup(new Dictionary<string, string>
            {
                [TriviBIMConfig.EnvTarget] = "2027",
                [TriviBIMConfig.EnvToolsets] = "query,create",
                [TriviBIMConfig.EnvReadOnly] = "true",
                [TriviBIMConfig.EnvAllowLanBind] = "1",
                [TriviBIMConfig.EnvEnableToolbaker] = "false",
                [TriviBIMConfig.EnvEnableAdaptiveBake] = "true",
                [TriviBIMConfig.EnvCacheSendCodeBodies] = "1",
                [TriviBIMConfig.EnvEnableToast] = "true",
            }));
            Assert.Equal("2027", config.Target);
            Assert.Equal(new[] { "query", "create" }, config.Toolsets);
            Assert.True(config.ReadOnly);
            Assert.True(config.AllowLanBind);
            Assert.False(config.EnableToolbaker);
            Assert.True(config.EnableAdaptiveBake);
            Assert.True(config.CacheSendCodeBodies);
            Assert.True(config.EnableToast);
        }

        [Fact]
        public void ApplyEnvVars_UnsetVarsLeaveFieldUnchanged()
        {
            var config = new TriviBIMConfig { Target = "2023" };
            TriviBIMConfig.ApplyEnvVars(config, EnvLookup(new Dictionary<string, string>()));
            Assert.Equal("2023", config.Target);
            Assert.Null(config.ReadOnly);
        }

        // --- LoadFromJsonFile ---------------------------------------------

        [Fact]
        public void LoadFromJsonFile_MissingFile_ReturnsNull()
        {
            var result = TriviBIMConfig.LoadFromJsonFile(Path.Combine(Path.GetTempPath(), "definitely-missing.json"));
            Assert.Null(result);
        }

        [Theory]
        [InlineData("{not-valid-json")]
        [InlineData("[]")]
        [InlineData("[{\"id\":1}]")]
        [InlineData("\"just a string\"")]
        [InlineData("42")]
        [InlineData("true")]
        [InlineData("null")]
        [InlineData("")]
        [InlineData("   \r\n  ")]
        [InlineData("element_id,Mark\n101,W1\n")]
        [InlineData("{} trailing")]
        [InlineData("{}{}")]
        [InlineData("{\"readOnly\":true,\"readOnly\":false}")]
        [InlineData("{\"enableSendCode\":false,\"EnableSendCode\":true}")]
        [InlineData("{\"readOnly\":\"not-a-bool\"}")]
        [InlineData("{\"readOnly\":\"false\"}")]
        [InlineData("{\"readOnly\":0}")]
        [InlineData("{\"enableSendCode\":\"true\"}")]
        [InlineData("{\"enableToolbaker\":1}")]
        [InlineData("{\"enableAdaptiveBake\":\"1\"}")]
        [InlineData("{\"allowLanBind\":1}")]
        [InlineData("{\"toolsets\":\"all\"}")]
        [InlineData("{\"responseWarnBytes\":500}")]
        [InlineData("{\"responseWarnBytes\":900000,\"responseBudgetBytes\":700000}")]
        [InlineData("{\"responseWarnBytes\":99999999999999999999999}")]
        public void LoadFromJsonFile_CorruptOrNonObjectJson_FailsClosed(string content)
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, content);
                var config = TriviBIMConfig.LoadFromJsonFile(path);
                Assert.NotNull(config);
                Assert.True(config.IsConfigCorrupt);
                Assert.Contains("CONFIG_CORRUPT", config.ConfigLoadError);
                Assert.Equal(config.ConfigLoadError, BakeRedactor.RedactForBake(config.ConfigLoadError));
                Assert.True(config.ReadOnlyOrDefault);
                Assert.False(config.EnableSendCodeOrDefault);
                Assert.False(config.EnableToolbakerOrDefault);
                Assert.False(config.EnableAdaptiveBakeOrDefault);
                Assert.False(config.AllowLanBindOrDefault);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void LoadFromJsonFile_EmptyJsonObject_SucceedsWithDefaults()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, "{}");
                var config = TriviBIMConfig.LoadFromJsonFile(path);
                Assert.NotNull(config);
                Assert.False(config.IsConfigCorrupt);
                Assert.Null(config.ConfigLoadError);
                Assert.False(config.ReadOnlyOrDefault);
                Assert.True(config.EnableSendCodeOrDefault);
                Assert.True(config.EnableToolbakerOrDefault);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void LoadFromJsonFile_LockedOrUnreadableFile_FailsClosed()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, "{\"readOnly\":true}");
                using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    var config = TriviBIMConfig.LoadFromJsonFile(path);
                    Assert.NotNull(config);
                    Assert.True(config.IsConfigCorrupt);
                    Assert.Contains("CONFIG_CORRUPT", config.ConfigLoadError);
                    Assert.Equal(config.ConfigLoadError, BakeRedactor.RedactForBake(config.ConfigLoadError));
                    Assert.True(config.ReadOnlyOrDefault);
                    Assert.False(config.EnableSendCodeOrDefault);
                    Assert.False(config.EnableToolbakerOrDefault);
                }
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void TypeCorruptConfig_IsNotMutatedOrUnlockedByCliOrTrySave()
        {
            var path = Path.Combine(Path.GetTempPath(), "trivibim-type-corrupt-" + Path.GetRandomFileName() + ".json");
            const string original = "{\"readOnly\":\"not-a-bool\",\"enableToast\":\"bad\"}";
            try
            {
                File.WriteAllText(path, original);

                var loaded = TriviBIMConfig.Load(
                    new[] { "--persist-send-code-bodies", "--enable-send-code" },
                    path,
                    EnvLookup(new Dictionary<string, string>
                    {
                        [TriviBIMConfig.EnvPersistSendCodeBodies] = "true",
                    }));

                Assert.True(loaded.IsConfigCorrupt);
                Assert.False(loaded.IsPersistSendCodeBodiesActive());
                Assert.Equal(original, File.ReadAllText(path));

                Assert.False(TriviBIMConfig.TrySaveEnableToast(true, out var saveError, path));
                Assert.False(string.IsNullOrWhiteSpace(saveError));
                Assert.Equal(original, File.ReadAllText(path));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async System.Threading.Tasks.Task Health_reports_config_corrupt_when_server_config_is_corrupt()
        {
            var prevConfig = TriviBIM.Server.ServerState.Config;
            var prevSend = TriviBIM.Server.ToolGateway.SendOverride;
            try
            {
                TriviBIM.Server.ServerState.Config = TriviBIMConfig.CreateFailClosed("CONFIG_CORRUPT: configuration file is not valid JSON.");
                TriviBIM.Server.ToolGateway.SendOverride = (cmd, _, _) =>
                    System.Threading.Tasks.Task.FromResult(Newtonsoft.Json.Linq.JObject.Parse("{\"ok\":true}"));

                var result = await TriviBIM.Server.HealthTools.Probe(
                    checkUpdates: false,
                    System.Threading.CancellationToken.None,
                    new TriviBIM.Server.ReleaseUpdateCheck(),
                    new Newtonsoft.Json.Linq.JObject());

                var textBlock = Assert.IsType<ModelContextProtocol.Protocol.TextContentBlock>(result.Content[0]);
                var payload = Newtonsoft.Json.Linq.JObject.Parse(textBlock.Text);
                Assert.Equal(true, payload["config"]?.Value<bool>("corrupt"));
                Assert.Equal("CONFIG_CORRUPT", payload["config"]?.Value<string>("code"));
            }
            finally
            {
                TriviBIM.Server.ServerState.Config = prevConfig;
                TriviBIM.Server.ToolGateway.SendOverride = prevSend;
            }
        }

        [Fact]
        public void LoadFromJsonFile_ValidUtf8Bom_Succeeds()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, "{\"readOnly\":true}", new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
                var config = TriviBIMConfig.LoadFromJsonFile(path);
                Assert.NotNull(config);
                Assert.False(config.IsConfigCorrupt);
                Assert.True(config.ReadOnlyOrDefault);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void LoadFromJsonFile_DirectoryAtConfigPath_FailsClosed()
        {
            var dir = Path.Combine(Path.GetTempPath(), "trivibim-corrupt-dir-" + Path.GetRandomFileName());
            Directory.CreateDirectory(dir);
            try
            {
                var config = TriviBIMConfig.LoadFromJsonFile(dir);
                Assert.NotNull(config);
                Assert.True(config.IsConfigCorrupt);
                Assert.True(config.ReadOnlyOrDefault);
                Assert.False(config.EnableSendCodeOrDefault);
            }
            finally { Directory.Delete(dir, recursive: true); }
        }

        [Fact]
        public void Load_And_LoadReadOnly_CorruptConfig_CannotBeRelaxedByEnvCliOrRuntimeOptions()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, "element_id,Mark\n1,D1\n");
                var relaxEnv = EnvLookup(new Dictionary<string, string>
                {
                    [TriviBIMConfig.EnvReadOnly] = "false",
                    [TriviBIMConfig.EnvEnableSendCode] = "true",
                    [TriviBIMConfig.EnvEnableToolbaker] = "true",
                    [TriviBIMConfig.EnvEnableAdaptiveBake] = "true",
                    [TriviBIMConfig.EnvAllowLanBind] = "true",
                });
                var relaxCli = new[]
                {
                    "--enable-send-code",
                    "--enable-toolbaker",
                    "--enable-adaptive-bake",
                    "--allow-lan-bind",
                };

                var loaded = TriviBIMConfig.Load(relaxCli, path, relaxEnv);
                Assert.True(loaded.IsConfigCorrupt);
                Assert.True(loaded.ReadOnlyOrDefault);
                Assert.False(loaded.EnableSendCodeOrDefault);
                Assert.False(loaded.EnableToolbakerOrDefault);
                Assert.False(loaded.EnableAdaptiveBakeOrDefault);
                Assert.False(loaded.AllowLanBindOrDefault);

                var readOnlyLoaded = TriviBIMConfig.LoadReadOnly(path, relaxEnv);
                var openRuntime = new TriviBIMConfig
                {
                    ReadOnly = false,
                    EnableSendCode = true,
                    EnableToolbaker = true,
                    EnableAdaptiveBake = true,
                };
                var merged = readOnlyLoaded.WithRuntimeOptions(openRuntime);
                Assert.True(merged.IsConfigCorrupt);
                Assert.True(merged.ReadOnlyOrDefault);
                Assert.False(merged.EnableSendCodeOrDefault);
                Assert.False(merged.EnableToolbakerOrDefault);
                Assert.False(merged.EnableAdaptiveBakeOrDefault);

                Assert.Contains("CONFIG_CORRUPT", ToolReadPolicy.Rejection("create_level", merged.ReadOnlyOrDefault,
                    merged.EnableSendCodeOrDefault, merged.EnableToolbakerOrDefault, merged.EnableAdaptiveBakeOrDefault, merged.IsConfigCorrupt));
                Assert.Contains("CONFIG_CORRUPT", ToolReadPolicy.Rejection("send_code_to_revit", merged.ReadOnlyOrDefault,
                    merged.EnableSendCodeOrDefault, merged.EnableToolbakerOrDefault, merged.EnableAdaptiveBakeOrDefault, merged.IsConfigCorrupt));
                Assert.Contains("CONFIG_CORRUPT", ToolReadPolicy.Rejection("run_baked_tool", merged.ReadOnlyOrDefault,
                    merged.EnableSendCodeOrDefault, merged.EnableToolbakerOrDefault, merged.EnableAdaptiveBakeOrDefault, merged.IsConfigCorrupt));
                Assert.Contains("CONFIG_CORRUPT", ToolReadPolicy.Rejection("apply_bake", merged.ReadOnlyOrDefault,
                    merged.EnableSendCodeOrDefault, merged.EnableToolbakerOrDefault, merged.EnableAdaptiveBakeOrDefault, merged.IsConfigCorrupt));
                Assert.Contains("CONFIG_CORRUPT", ToolReadPolicy.Rejection("batch_execute", merged.ReadOnlyOrDefault,
                    merged.EnableSendCodeOrDefault, merged.EnableToolbakerOrDefault, merged.EnableAdaptiveBakeOrDefault, merged.IsConfigCorrupt));
                Assert.Contains("CONFIG_CORRUPT", ToolReadPolicy.Rejection("open_model", merged.ReadOnlyOrDefault,
                    merged.EnableSendCodeOrDefault, merged.EnableToolbakerOrDefault, merged.EnableAdaptiveBakeOrDefault, merged.IsConfigCorrupt));
                Assert.Contains("CONFIG_CORRUPT", ToolReadPolicy.Rejection("list_baked_tools", merged.ReadOnlyOrDefault,
                    merged.EnableSendCodeOrDefault, merged.EnableToolbakerOrDefault, merged.EnableAdaptiveBakeOrDefault, merged.IsConfigCorrupt));
                Assert.Null(ToolReadPolicy.Rejection("get_document_state", merged.ReadOnlyOrDefault,
                    merged.EnableSendCodeOrDefault, merged.EnableToolbakerOrDefault, merged.EnableAdaptiveBakeOrDefault, merged.IsConfigCorrupt));

                // Server toolset/catalog resolution drops toolbaker and write tools under corrupt config.
                var toolsets = TriviBIM.Server.ToolsetFilter.Resolve(loaded);
                Assert.DoesNotContain("toolbaker", toolsets);
                var catalog = TriviBIM.Server.ServerToolCatalogBuilder.Build(toolsets, loaded);
                Assert.DoesNotContain(catalog.Tools, t => t.McpName == "revit_send_code_to_revit" || t.McpName == "revit_batch_execute" || t.McpName == "revit_run_baked_tool");
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void LoadFromJsonFile_ValidJson_PopulatesFields()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, @"{
                    ""target"":""2024"",
                    ""toolsets"":[""query"",""view""],
                    ""readOnly"":true,
                    ""enableToolbaker"":false,
                    ""enableAdaptiveBake"":true,
                    ""cacheSendCodeBodies"":true
                }");
                var config = TriviBIMConfig.LoadFromJsonFile(path);
                Assert.NotNull(config);
                Assert.Equal("2024", config.Target);
                Assert.Equal(new[] { "query", "view" }, config.Toolsets);
                Assert.True(config.ReadOnly);
                Assert.Null(config.AllowLanBind); // absent → null
                Assert.False(config.EnableToolbaker);
                Assert.True(config.EnableAdaptiveBake);
                Assert.True(config.CacheSendCodeBodies);
            }
            finally { File.Delete(path); }
        }

        // --- Load (end-to-end precedence: CLI > env > JSON) ----------------

        [Fact]
        public void Load_CliOverridesEnvOverridesJson()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, @"{""target"":""2022"",""readOnly"":false}");

                var env = EnvLookup(new Dictionary<string, string>
                {
                    [TriviBIMConfig.EnvTarget]    = "2025",
                    [TriviBIMConfig.EnvReadOnly]  = "true",
                });

                var cli = new[] { "--target", "2027" }; // CLI only overrides target

                var config = TriviBIMConfig.Load(cli, path, env);

                Assert.Equal("2027", config.Target);   // CLI wins
                Assert.True(config.ReadOnly);          // env wins (CLI didn't set)
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void Load_NoArgs_SkipsCliLayer()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, @"{""target"":""2024""}");
                var config = TriviBIMConfig.Load(args: null, configFilePath: path, envLookup: EnvLookup(new Dictionary<string, string>()));
                Assert.Equal("2024", config.Target);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void Load_NoSourcesAtAll_ReturnsDefaults()
        {
            var config = TriviBIMConfig.Load(
                args: System.Array.Empty<string>(),
                configFilePath: Path.Combine(Path.GetTempPath(), "never-exists.json"),
                envLookup: EnvLookup(new Dictionary<string, string>()));
            Assert.Null(config.Target);
            Assert.Null(config.Toolsets);
            Assert.False(config.ReadOnlyOrDefault);
            Assert.False(config.AllowLanBindOrDefault);
            Assert.True(config.EnableToolbakerOrDefault); // default ON per aspect #5
            Assert.False(config.EnableAdaptiveBakeOrDefault);
            Assert.False(config.CacheSendCodeBodiesOrDefault);
            Assert.True(config.EnableToastOrDefault);
        }

        // --- OrDefault accessors ------------------------------------------

        [Fact]
        public void OrDefault_UnsetFieldsFallToCodeDefaults()
        {
            var config = new TriviBIMConfig();
            Assert.False(config.ReadOnlyOrDefault);
            Assert.False(config.AllowLanBindOrDefault);
            Assert.True(config.EnableToolbakerOrDefault);
            Assert.False(config.EnableAdaptiveBakeOrDefault);
            Assert.False(config.CacheSendCodeBodiesOrDefault);
            Assert.True(config.EnableToastOrDefault);
        }

        [Fact]
        public void OrDefault_ExplicitValuesWinOverDefaults()
        {
            var config = new TriviBIMConfig
            {
                ReadOnly = true,
                AllowLanBind = true,
                EnableToolbaker = false,
                EnableAdaptiveBake = true,
                CacheSendCodeBodies = true,
                EnableToast = true,
            };
            Assert.True(config.ReadOnlyOrDefault);
            Assert.True(config.AllowLanBindOrDefault);
            Assert.False(config.EnableToolbakerOrDefault);
            Assert.True(config.EnableAdaptiveBakeOrDefault);
            Assert.True(config.CacheSendCodeBodiesOrDefault);
            Assert.True(config.EnableToastOrDefault);
        }

        [Fact]
        public void SaveEnableToast_PreservesOtherKeysAndSetsFlag()
        {
            var path = Path.Combine(Path.GetTempPath(), "trivibim-toast-save-" + Path.GetRandomFileName() + ".json");
            try
            {
                File.WriteAllText(path, @"{""target"":""2026"",""readOnly"":true}");
                TriviBIMConfig.SaveEnableToast(true, path);

                var reloaded = TriviBIMConfig.LoadFromJsonFile(path);
                Assert.NotNull(reloaded);
                Assert.Equal("2026", reloaded.Target);
                Assert.True(reloaded.ReadOnly);
                Assert.True(reloaded.EnableToast);

                TriviBIMConfig.SaveEnableToast(false, path);
                reloaded = TriviBIMConfig.LoadFromJsonFile(path);
                Assert.False(reloaded.EnableToast);
                Assert.Equal("2026", reloaded.Target);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public void TrySaveEnableToast_reports_malformed_config_without_overwriting_it()
        {
            var path = Path.Combine(Path.GetTempPath(), "trivibim-toast-save-invalid-" + Path.GetRandomFileName() + ".json");
            const string original = "{ invalid json";
            try
            {
                File.WriteAllText(path, original);

                string error;
                var ok = TriviBIMConfig.TrySaveEnableToast(true, out error, path);

                Assert.False(ok);
                Assert.False(string.IsNullOrWhiteSpace(error));
                Assert.Equal(original, File.ReadAllText(path));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public void TrySaveEnableToast_retries_when_destination_is_briefly_held_open_for_read()
        {
            var dir = Path.Combine(Path.GetTempPath(), "trivibim-config-retry-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "trivibim.config.json");
            try
            {
                Assert.True(TriviBIMConfig.TrySaveEnableToast(false, out _, path));
                using (var opened = new ManualResetEventSlim())
                {
                    var holder = new Thread(() =>
                    {
                        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                        {
                            opened.Set();
                            Thread.Sleep(30);
                        }
                    }) { IsBackground = true };
                    holder.Start();
                    try
                    {
                        Assert.True(opened.Wait(TimeSpan.FromSeconds(5)));
                        var ok = TriviBIMConfig.TrySaveEnableToast(true, out var error, path);
                        Assert.True(ok, error);
                    }
                    finally { holder.Join(TimeSpan.FromSeconds(5)); }
                }

                var reloaded = TriviBIMConfig.LoadFromJsonFile(path);
                Assert.NotNull(reloaded);
                Assert.True(reloaded.EnableToast);
                Assert.Empty(Directory.GetFiles(dir, "*.tmp"));
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void TrySaveEnableToast_returns_false_and_cleans_temp_file_when_destination_stays_locked()
        {
            var dir = Path.Combine(Path.GetTempPath(), "trivibim-config-locked-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "trivibim.config.json");
            try
            {
                Assert.True(TriviBIMConfig.TrySaveEnableToast(false, out _, path));
                var original = File.ReadAllText(path);

                bool ok;
                string error;
                using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                    ok = TriviBIMConfig.TrySaveEnableToast(true, out error, path);

                Assert.False(ok);
                Assert.False(string.IsNullOrWhiteSpace(error));
                Assert.Equal(original, File.ReadAllText(path));
                Assert.Empty(Directory.GetFiles(dir, "*.tmp"));
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }
    }
}
