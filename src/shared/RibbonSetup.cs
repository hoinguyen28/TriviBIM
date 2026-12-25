using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Windows.Media;
using Autodesk.Revit.UI;
using TriviBIM.Plugin.Localization;
using TriviBIM.Plugin.ToolBaker;

namespace TriviBIM.Plugin
{
    public class RibbonResult
    {
        public PushButton ToggleButton { get; set; }
        public PushButton HistoryButton { get; set; }
        public PushButton ToastButton { get; set; }
        public PushButton CopyInfoButton { get; set; }
        public PushButton ReportsButton { get; set; }
        public PushButton IssuesButton { get; set; }
        public PushButton BakeInboxButton { get; set; }
        public PushButton SettingsButton { get; set; }
        public PushButton ToolsButton { get; set; }
        public PushButton LanguageButton { get; set; }
        public PushButton AboutButton { get; set; }
    }

    public static class RibbonSetup
    {
        private const string TabName = "TriviBIM";
        private const string AddinPanel = "Addin";
        private const string ConnectionPanel = "Connection";
        private const string MonitorPanel = "Monitor";
        private const string SettingsPanel = "Settings";
        private const string BakedPanel = "BakedTools";

        private static readonly HashSet<string> CreatedButtons = new HashSet<string>();
        private static readonly Dictionary<string, RibbonPanel> Panels = new Dictionary<string, RibbonPanel>();

        public static RibbonResult Create(UIControlledApplication application, TriviBIMConfig config = null, BakedToolRuntimeCache runtimeCache = null)
        {
            EnsureTab(application);
            var result = new RibbonResult();

            Addin.AddinRibbon.Create(ResolvePanel(application, AddinPanel));

            var connection = ResolvePanel(application, ConnectionPanel);
            result.ToggleButton = AddPushButton(connection, ButtonData("ToggleMcp", "ToggleMcpCommand",
                L.T("ribbon.toggle.text.stopped"), L.T("ribbon.toggle.tooltip.stopped"),
                IconGenerator.McpOff32, IconGenerator.McpOff16));
            result.CopyInfoButton = AddPushButton(connection, ButtonData("CopyConnectionInfo", "CopyConnectionInfoCommand",
                L.T("ribbon.copyInfo.text"), L.T("ribbon.copyInfo.tooltip"), Views.ReportAssets.Copy));

            var monitor = ResolvePanel(application, MonitorPanel);
            result.ReportsButton = AddPushButton(monitor, ButtonData("ShowReports", "ShowReportsCommand",
                L.T("ribbon.reports.text"), L.T("ribbon.reports.tooltip"), Views.ReportAssets.Report));
            result.HistoryButton = AddPushButton(monitor, ButtonData("ShowHistory", "ShowHistoryCommand",
                L.T("ribbon.history.text", ("count", 0)), L.T("ribbon.history.tooltip"),
                IconGenerator.History32, IconGenerator.History16));
            result.IssuesButton = AddPushButton(monitor, ButtonData("ShowIssues", "ShowIssuesCommand",
                L.T("ribbon.issues.text"), L.T("ribbon.issues.tooltip"), Views.ReportAssets.Issues));

            var settings = ResolvePanel(application, SettingsPanel);
            result.SettingsButton = AddPushButton(settings, ButtonData("ShowSettings", "ShowSettingsCommand",
                L.T("ribbon.settings.text"), L.T("ribbon.settings.tooltip"), Views.ReportAssets.Settings));
            result.ToolsButton = AddPushButton(settings, ButtonData("ShowTools", "ShowToolsCommand",
                L.T("ribbon.tools.text"), L.T("ribbon.tools.tooltip"), Views.ReportAssets.Tools));

            var toastEnabled = config?.EnableToastOrDefault == true;
            var stack = settings.AddStackedItems(
                ButtonData("ToggleToast", "ToggleToastCommand", L.T("ribbon.toast.text"),
                    toastEnabled ? L.T("ribbon.toast.tooltip.enabled") : L.T("ribbon.toast.tooltip.disabled"),
                    toastEnabled ? IconGenerator.ToastOn32 : IconGenerator.ToastOff32,
                    toastEnabled ? IconGenerator.ToastOn16 : IconGenerator.ToastOff16),
                ButtonData("ShowSettingsLanguage", "ShowSettingsLanguageCommand",
                    Views.Settings.InvariantLanguageText.RibbonCaption, L.T("ribbon.language.tooltip"),
                    IconGenerator.Language32, IconGenerator.Language16),
                ButtonData("ShowAbout", "ShowAboutCommand", L.T("ribbon.about.text"), L.T("ribbon.about.tooltip"),
                    IconGenerator.Info32, IconGenerator.Info16));
            result.ToastButton = stack[0] as PushButton;
            result.LanguageButton = stack[1] as PushButton;
            result.AboutButton = stack[2] as PushButton;

            if (config?.EnableAdaptiveBakeOrDefault == true)
            {
                result.BakeInboxButton = AddPushButton(ResolvePanel(application, BakedPanel),
                    ButtonData("ShowBakeInbox", "ShowBakeInboxCommand",
                        L.T("ribbon.bakeInbox.text"), L.T("ribbon.bakeInbox.tooltip"),
                        IconGenerator.Info32, IconGenerator.Info16));
                AddOrUpdateBakedToolButtons(application, runtimeCache);
            }

            return result;
        }

        public static void RefreshPanelTitles()
        {
            foreach (var entry in Panels)
                entry.Value.Title = PanelTitle(entry.Key);
        }

        public static void AddOrUpdateBakedToolButtons(UIControlledApplication application, BakedToolRuntimeCache runtimeCache)
        {
            if (application == null || runtimeCache == null)
                return;

            var assemblyPath = Assembly.GetExecutingAssembly().Location;
            var panel = ResolvePanel(application, BakedPanel);
            foreach (var entry in runtimeCache.GetRibbonEntries())
            {
                if (entry.RibbonSlot <= 0 || entry.RibbonSlot > BakedToolRuntimeCache.MaxRibbonSlots)
                    continue;

                var buttonName = "BakedToolSlot" + entry.RibbonSlot.ToString("00");
                if (CreatedButtons.Contains(buttonName))
                    continue;

                var data = new PushButtonData(
                    buttonName,
                    ShortLabel(entry.DisplayName),
                    assemblyPath,
                    "TriviBIM.Plugin.Commands.RunBakedRibbonSlot" + entry.RibbonSlot.ToString("00") + "Command")
                {
                    LargeImage = IconGenerator.Info32,
                    Image = IconGenerator.Info16,
                    ToolTip = entry.Description
                };

                try
                {
                    panel.AddItem(data);
                    CreatedButtons.Add(buttonName);
                }
                catch
                {
                    CreatedButtons.Add(buttonName);
                }
            }
        }

        private static PushButtonData ButtonData(string name, string command, string text, string tooltip,
            ImageSource large, ImageSource small)
        {
            return new PushButtonData(name, text, Assembly.GetExecutingAssembly().Location, "TriviBIM.Plugin.Commands." + command)
            {
                LargeImage = large,
                Image = small,
                ToolTip = tooltip
            };
        }

        private static PushButtonData ButtonData(string name, string command, string text, string tooltip, DrawingImage icon) =>
            ButtonData(name, command, text, tooltip, Views.ReportAssets.Bitmap(icon, 32), Views.ReportAssets.Bitmap(icon, 16));

        private static PushButton AddPushButton(RibbonPanel panel, PushButtonData data) => panel.AddItem(data) as PushButton;

        private static string ShortLabel(string label)
        {
            if (string.IsNullOrWhiteSpace(label))
                return L.T("ribbon.bakedTool.fallback");
            return label.Length <= 18 ? label : label.Substring(0, 18);
        }

        private static void EnsureTab(UIControlledApplication application)
        {
            // Revit has no "tab exists" query; it throws when the name is already taken.
            try { application.CreateRibbonTab(TabName); }
            catch (Autodesk.Revit.Exceptions.ArgumentException) { }
        }

        private static RibbonPanel ResolvePanel(UIControlledApplication application, string panelName)
        {
            if (Panels.TryGetValue(panelName, out var known)) return known;

            var panel = application.GetRibbonPanels(TabName).FirstOrDefault(p => p.Name == panelName)
                ?? application.CreateRibbonPanel(TabName, panelName);
            panel.Title = PanelTitle(panelName);
            Panels[panelName] = panel;
            return panel;
        }

        private static string PanelTitle(string panelName)
        {
            switch (panelName)
            {
                case AddinPanel: return L.T("ribbon.panel.addin");
                case ConnectionPanel: return L.T("ribbon.panel.connection");
                case MonitorPanel: return L.T("ribbon.panel.monitor");
                case SettingsPanel: return L.T("ribbon.panel.settings");
                default: return L.T("ribbon.panel.baked");
            }
        }
    }
}
