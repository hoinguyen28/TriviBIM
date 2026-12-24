using System;
using System.IO;
using TriviBIM.Plugin;
using Xunit;

namespace TriviBIM.Tests
{
    [Collection("Sequential")]
    public class SendCodeJournalGateTests : IDisposable
    {
        private readonly string _tempDir;
        private readonly string _tempConfigPath;

        public SendCodeJournalGateTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), $"journal-gate-test-{Guid.NewGuid():N}");
            Directory.CreateDirectory(_tempDir);
            SendCodeJournal.LocalAppDataOverride = _tempDir;
            McpLogger.LocalAppDataOverride = _tempDir;
            McpLogger.Initialize(enabled: true);

            _tempConfigPath = Path.Combine(_tempDir, "trivibim.config.json");
            // SendCodeJournalGate calls TriviBIMConfig.Load(args: null) with no path —
            // the override keeps this test off the user's real config file.
            TriviBIMConfig.ConfigFilePathOverride = _tempConfigPath;
            TriviBIMConfig.SavePersistSendCodeBodies(true, DateTimeOffset.UtcNow.AddHours(2), _tempConfigPath);
            var config = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(_tempConfigPath));
            config["enableCallLog"] = true;
            File.WriteAllText(_tempConfigPath, config.ToString());
        }

        public void Dispose()
        {
            SendCodeJournal.LocalAppDataOverride = null;
            McpLogger.LocalAppDataOverride = null;
            TriviBIMConfig.ConfigFilePathOverride = null;
            if (Directory.Exists(_tempDir))
            {
                try { Directory.Delete(_tempDir, true); } catch { }
            }
        }

        [Fact]
        public void OnSendCodeLogged_WhenNonSendCodeTool_DoesNothing()
        {
            SendCodeJournalGate.OnSendCodeLogged(
                "get_current_view_info",
                "{}",
                null,
                true,
                10,
                null,
                "{}");

            Assert.False(File.Exists(SendCodeJournal.JournalPath));
        }

        [Fact]
        public void OnSendCodeLogged_WhenSendCodeTool_AppendsToJournal()
        {
            SendCodeJournalGate.OnSendCodeLogged(
                "send_code_to_revit",
                "{}",
                "var x = 1;",
                true,
                15,
                null,
                "{}");

            Assert.True(File.Exists(SendCodeJournal.JournalPath));
            var lines = File.ReadAllLines(SendCodeJournal.JournalPath);
            Assert.Single(lines);
            Assert.Contains("var x = 1;", lines[0]);
        }

        [Fact]
        public void OnSendCodeLogged_WhenPersistenceIsOff_StillPurgesExpiredBodies()
        {
            Assert.True(SendCodeJournalGate.OnSendCodeLogged("send_code_to_revit", "{}", "var x = 1;", true, 15, null, "{}"));
            File.WriteAllText(Path.Combine(_tempDir, "send-code-journal.disabled-at"), DateTimeOffset.UtcNow.AddDays(-8).ToString("o"));
            // Explicit runtime config, as McpEventHandler passes, so a machine-level persistence env var cannot interfere.
            var off = new TriviBIMConfig { EnableCallLog = true, PersistSendCodeBodies = false };

            Assert.True(SendCodeJournalGate.OnSendCodeLogged("send_code_to_revit", "{}", "var y = 2;", true, 15, null, "{}", off));

            Assert.False(File.Exists(SendCodeJournal.JournalPath));
            Assert.False(File.Exists(Path.Combine(_tempDir, "send-code-journal.disabled-at")));
        }
    }
}
