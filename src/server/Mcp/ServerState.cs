using TriviBIM.Plugin;
using TriviBIM.ToolCatalog;
using Newtonsoft.Json;

namespace TriviBIM.Server
{
    internal static class ServerState
    {
        public static TriviBIMConfig Config { get; set; }

        public static TriviBIM.ToolCatalog.ToolCatalog ToolCatalog { get; set; }

        public static bool IsReadOnly => Config?.ReadOnlyOrDefault ?? false;

        internal const string ReadOnlyTargetGuidance =
            "List candidates with revit_list_available_targets, then restart the gateway with --read-only --target pid:<n> for the intended process. Read-only sessions cannot change the target binding through a tool.";

        public static string BlockIfReadOnly(string toolName)
        {
            if (!IsReadOnly || ToolReadPolicy.IsReadOnly(toolName)) return null;
            return JsonConvert.SerializeObject(new
            {
                success = false,
                error = "read_only_mode",
                tool = toolName,
                message = $"Tool '{toolName}' is disabled because the server is running with --read-only."
            }, Formatting.Indented);
        }
    }
}
