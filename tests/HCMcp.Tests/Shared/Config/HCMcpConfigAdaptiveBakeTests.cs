using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HCMcp.Plugin;
using HCMcp.Server;
using Xunit;

namespace HCMcp.Tests
{
    public class HCMcpConfigAdaptiveBakeTests
    {
        private static Func<string, string> EnvLookup(Dictionary<string, string> map) =>
            name => map.TryGetValue(name, out var v) ? v : null;

        [Fact]
        public void Defaults_AdaptiveBakeFlagsOffAndToolbakerOn()
        {
            var config = new HCMcpConfig();
            Assert.Equal("HCMCP_ENABLE_ADAPTIVE_BAKE", HCMcpConfig.EnvEnableAdaptiveBake);
            Assert.Equal("HCMCP_CACHE_SEND_CODE_BODIES", HCMcpConfig.EnvCacheSendCodeBodies);
            Assert.False(config.EnableAdaptiveBakeOrDefault);
            Assert.False(config.CacheSendCodeBodiesOrDefault);
            Assert.True(config.EnableToolbakerOrDefault);
        }

        [Fact]
        public void Load_EnableAdaptiveBake_EnvOverridesJson()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, @"{""enableAdaptiveBake"":false}");
                var env = EnvLookup(new Dictionary<string, string>
                {
                    [HCMcpConfig.EnvEnableAdaptiveBake] = "true",
                });

                var config = HCMcpConfig.Load(Array.Empty<string>(), path, env);

                Assert.True(config.EnableAdaptiveBake);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void Load_EnableAdaptiveBake_CliOverridesEnv()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, @"{""enableAdaptiveBake"":false}");
                var env = EnvLookup(new Dictionary<string, string>
                {
                    [HCMcpConfig.EnvEnableAdaptiveBake] = "true",
                });

                var config = HCMcpConfig.Load(new[] { "--disable-adaptive-bake" }, path, env);

                Assert.False(config.EnableAdaptiveBake);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void Load_CacheSendCodeBodies_EnvOverridesJson()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, @"{""cacheSendCodeBodies"":false}");
                var env = EnvLookup(new Dictionary<string, string>
                {
                    [HCMcpConfig.EnvCacheSendCodeBodies] = "yes",
                });

                var config = HCMcpConfig.Load(Array.Empty<string>(), path, env);

                Assert.True(config.CacheSendCodeBodies);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void Load_CacheSendCodeBodies_CliOverridesEnv()
        {
            var path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, @"{""cacheSendCodeBodies"":false}");
                var env = EnvLookup(new Dictionary<string, string>
                {
                    [HCMcpConfig.EnvCacheSendCodeBodies] = "true",
                });

                var config = HCMcpConfig.Load(new[] { "--no-cache-send-code-bodies" }, path, env);

                Assert.False(config.CacheSendCodeBodies);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void PrintHelp_ListsAdaptiveBakeFlagsAndEnvVars()
        {
            var help = CaptureProgramHelp();

            Assert.Contains("--enable-adaptive-bake", help);
            Assert.Contains("--disable-adaptive-bake", help);
            Assert.Contains("--cache-send-code-bodies", help);
            Assert.Contains("--no-cache-send-code-bodies", help);
            Assert.Contains(HCMcpConfig.EnvEnableAdaptiveBake, help);
            Assert.Contains(HCMcpConfig.EnvCacheSendCodeBodies, help);
        }

        private static string CaptureProgramHelp()
        {
            var method = typeof(Program).GetMethod("PrintHelp", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(method);

            var originalOut = Console.Out;
            using (var writer = new StringWriter())
            {
                try
                {
                    Console.SetOut(writer);
                    method.Invoke(null, null);
                    return writer.ToString();
                }
                finally
                {
                    Console.SetOut(originalOut);
                }
            }
        }
    }
}
