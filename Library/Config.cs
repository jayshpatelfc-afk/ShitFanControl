using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Text;
using System.Xml;
using OmenMon.Hardware.Bios;
using OmenMon.Hardware.Ec;
using OmenMon.Hardware.Platform;
using OmenMon.Library.Locale;
namespace OmenMon.Library {
    public static partial class Config {
#region Initialization
        public static bool IsInitialized { get; private set; }
        public static ILocale Locale;
        public static void Initialize() {
            if(!IsInitialized) {
                try {
                    FilePath = Path.ChangeExtension(AppFile, ".xml");
                } catch { }
                if(!LocaleInit("Override"))
                    App.Exit(Config.ExitStatus.ErrorLocale);
                Load();
                IsInitialized = true;
            }
        }
        public static bool LocaleInit() {
            if((Locale = OmenMon.Library.Locale.Locale.Instance) == null) {
                App.Error("ErrLocaleNull");
                return false;
            }
            return true;
        }
        public static bool LocaleInit(string language) {
            if(!LocaleInit())
                return false;
            Locale.SetLanguage(language);
            return true;
        }
#endregion
#region Configuration Retrieval
        private static bool GetBool(XmlDocument xml, string node, out bool value) {
            value = false;
            try {
                if(Conv.GetBool(xml.SelectSingleNode(node).InnerText, out value))
                    return true;
            } catch {  }
            return false;
        }
        private static string GetString(XmlDocument xml, string node) {
            string value = "";
            try {
                value = xml.SelectSingleNode(node).InnerText;
            } catch {  }
            return (value == null ? "" : value);
        }
        private static bool GetWord(XmlDocument xml, string node, out ushort value) {
            value = 0;
            try {
                if(Conv.GetWord(xml.SelectSingleNode(node).InnerText, out value))
                    return true;
            } catch {  }
            return false;
        }
        public static void Load() {
            if(FilePath != "" && File.Exists(FilePath)) {
                try {
                    XmlDocument xml = new XmlDocument();
                    xml.Load(FilePath);
                    XmlTemplate = Config.Locale.Get("_ConfigXmlTemplate");
                    bool flag;
                    ushort value;
                    if(GetBool(xml, XmlPrefix + "AutoConfig", out flag))
                        AutoConfig = flag;
                    if(GetBool(xml, XmlPrefix + "AutoStartup", out flag))
                        AutoStartup = flag;
                    if(GetBool(xml, XmlPrefix + "BiosErrorReporting", out flag))
                        BiosErrorReporting = flag;
                    if(GetWord(xml, XmlPrefix + "EcFailLimit", out value))
                        EcFailLimit = value;
                    if(GetWord(xml, XmlPrefix + "EcMonInterval", out value))
                        EcMonInterval = value;
                    if(GetWord(xml, XmlPrefix + "EcMutexTimeout", out value))
                        EcMutexTimeout = value;
                    if(GetWord(xml, XmlPrefix + "EcRetryLimit", out value))
                        EcRetryLimit = value;
                    if(GetWord(xml, XmlPrefix + "EcWaitLimit", out value))
                        EcWaitLimit = value;
                    if(GetBool(xml, XmlPrefix + "FanCountdownExtendAlways", out flag))
                        FanCountdownExtendAlways = flag;
                    if(GetWord(xml, XmlPrefix + "FanCountdownExtendInterval", out value))
                        FanCountdownExtendInterval = value;
                    if(GetWord(xml, XmlPrefix + "FanCountdownExtendThreshold", out value))
                        FanCountdownExtendThreshold = value;
                    if(GetWord(xml, XmlPrefix + "FanLevelMax", out value))
                        FanLevelMax = value;
                    if(GetWord(xml, XmlPrefix + "FanLevelMin", out value))
                        FanLevelMin = value;
                    if(GetBool(xml, XmlPrefix + "FanLevelNeedManual", out flag))
                        FanLevelNeedManual = flag;
                    if(GetBool(xml, XmlPrefix + "FanLevelUseEc", out flag))
                        FanLevelUseEc = flag;
                    FanProgramDefault =
                        GetString(xml, XmlPrefix + "FanProgramDefault");
                    FanProgramDefaultAlt =
                        GetString(xml, XmlPrefix + "FanProgramDefaultAlt");
                    if(GetBool(xml, XmlPrefix + "FanProgramModeCheckFirst", out flag))
                        FanProgramModeCheckFirst = flag;
                    if(GetBool(xml, XmlPrefix + "FanProgramSuspend", out flag))
                        FanProgramSuspend = flag;
                    GpuPowerDefault =
                        GetString(xml, XmlPrefix + "GpuPowerDefault");
                    if(GetWord(xml, XmlPrefix + "GpuPowerSetInterval", out value))
                        GpuPowerSetInterval = value;
                    if(GetBool(xml, XmlPrefix + "GuiCloseWindowExit", out flag))
                        GuiCloseWindowExit = flag;
                    if(GetBool(xml, XmlPrefix + "GuiDpiChangeResize", out flag))
                        GuiDpiChangeResize = flag;
                    if(GetBool(xml, XmlPrefix + "GuiDynamicIcon", out flag))
                        GuiDynamicIcon = flag;
                    if(GetBool(xml, XmlPrefix + "GuiDynamicIconHasBackground", out flag))
                        GuiDynamicIconHasBackground = flag;
                    if(GetBool(xml, XmlPrefix + "GuiStayOnTop", out flag))
                        GuiStayOnTop = flag;
                    if(GetWord(xml, XmlPrefix + "GuiSysInfoFontSize", out value))
                        GuiSysInfoFontSize = value;
                    if(GetWord(xml, XmlPrefix + "GuiTipDuration", out value))
                        GuiTipDuration = value;
                    if(GetBool(xml, XmlPrefix + "KeyToggleFanProgram", out flag))
                        KeyToggleFanProgram = flag;
                    if(GetBool(xml, XmlPrefix + "KeyToggleFanProgramCycleAll", out flag))
                        KeyToggleFanProgramCycleAll = flag;
                    if(GetBool(xml, XmlPrefix + "KeyToggleFanProgramShowGuiFirst", out flag))
                        KeyToggleFanProgramShowGuiFirst = flag;
                    if(GetBool(xml, XmlPrefix + "KeyToggleFanProgramSilent", out flag))
                        KeyToggleFanProgramSilent = flag;
                    if(GetWord(xml, XmlPrefix + "PresetRefreshRateHigh", out value))
                        PresetRefreshRateHigh = value;
                    if(GetWord(xml, XmlPrefix + "PresetRefreshRateLow", out value))
                        PresetRefreshRateLow = value;
                    if(GetWord(xml, XmlPrefix + "UpdateIconInterval", out value))
                        UpdateIconInterval = value;
                    if(GetWord(xml, XmlPrefix + "UpdateMonitorInterval", out value))
                        UpdateMonitorInterval = value;
                    if(GetWord(xml, XmlPrefix + "UpdateProgramInterval", out value))
                        UpdateProgramInterval = value;
                    if(GetBool(xml, XmlPrefixKeyCustomAction + "Enabled", out flag))
                        KeyCustomActionEnabled = flag;
                    KeyCustomActionExecCmd =
                        GetString(xml, XmlPrefixKeyCustomAction + "ExecCmd");
                    KeyCustomActionExecArgs =
                        GetString(xml, XmlPrefixKeyCustomAction + "ExecArgs");
                    if(GetBool(xml, XmlPrefixKeyCustomAction + "Minimized", out flag))
                        KeyCustomActionMinimized = flag;
                    SortedDictionary<string, BiosData.ColorTable> ColorPresetXml
                        = new SortedDictionary<string, BiosData.ColorTable>();
                    foreach(XmlNode node in xml.SelectNodes(XmlPrefixColorPreset)) {
                        try {
                            BiosData.ColorTable colorTable = new BiosData.ColorTable(node.InnerText);
                            ColorPresetXml[node.Attributes[XmlAttrColorPresetName].Value] = colorTable;
                        } catch { }
                    }
                    if(ColorPresetXml.Count > 0)
                        ColorPreset = ColorPresetXml;
                    SysInfoRtfHeader = SysInfoRtfPreHeader +
                        "{\\colortbl;"
                        + Conv.GetColorStringRtf(SystemColors.GrayText.ToArgb())
                        + Conv.GetColorStringRtf(0)
                        + Conv.GetColorStringRtf(GuiColorTextTeal)
                        + Conv.GetColorStringRtf(GuiColorWarmDark)
                        + Conv.GetColorStringRtf(GuiColorTextBlue)
                        + Conv.GetColorStringRtf(GuiColorWarmLite)
                        + "}";
                    bool usable = false;
                    Dictionary<string, TemperatureSensorData> TemperatureSensorXml
                        = new Dictionary<string, TemperatureSensorData>();
                    foreach(XmlNode node in xml.SelectNodes(XmlPrefixTemperatureSensor)) {
                        try {
                            if(TemperatureSensorXml.Count >= TemperatureSensorMax)
                                break;
                            bool use = true;
                            try {
                                Conv.GetBool(node.Attributes[XmlAttrTemperatureSensorUse].Value, out use);
                            } catch {  }
                            if(node.Attributes[XmlAttrTemperatureSensorSource].Value
                                == XmlAttrTemperatureSensorSourceValueEc)
                                TemperatureSensorXml[node.Attributes[XmlAttrTemperatureSensorName].Value] =
                                    new TemperatureSensorData(
                                        PlatformData.LinkType.EmbeddedController,
                                        (byte) Enum.Parse(typeof(EmbeddedControllerData.Register),
                                            node.Attributes[XmlAttrTemperatureSensorName].Value), use);
                            else if(node.Attributes[XmlAttrTemperatureSensorSource].Value
                                == XmlAttrTemperatureSensorSourceValueBios)
                                TemperatureSensorXml[XmlAttrTemperatureSensorSourceValueBios] =
                                    new TemperatureSensorData(PlatformData.LinkType.WmiBios, use);
                            else throw new ArgumentOutOfRangeException();
                            if(use) usable = true;
                        } catch { }
                    }
                    if(TemperatureSensorXml.Count > 0 && usable)
                        TemperatureSensor = TemperatureSensorXml;
                    foreach(XmlNode node in xml.SelectNodes(XmlPrefixFanProgram)) {
                        try {
                            SortedDictionary<byte, byte[]> levels =
                                new SortedDictionary<byte, byte[]>();
                            foreach(XmlNode subnode in node.SelectNodes(XmlElementFanProgramLevel)) {
                                levels[Conv.GetByte(
                                    subnode.Attributes[XmlAttrFanProgramLevelTemperature].Value)] =
                                        new byte[] {
                                            Conv.GetByte(subnode[XmlElementFanProgramLevelCpu].InnerText),
                                            Conv.GetByte(subnode[XmlElementFanProgramLevelGpu].InnerText)};
                            }
                            FanProgram[node.Attributes[XmlAttrFanProgramName].Value] =
                                new FanProgramData(
                                    node.Attributes[XmlAttrFanProgramName].Value,
                                    (BiosData.FanMode) Enum.Parse(typeof(BiosData.FanMode), node[XmlElementFanProgramMode].InnerText),
                                    (BiosData.GpuPowerLevel) Enum.Parse(typeof(BiosData.GpuPowerLevel), node[XmlElementFanProgramPower].InnerText),
                                    levels);
                        } catch { }
                    }
                } catch {
                }
            }
        }
#endregion
#region Configuration Saving
        public static void Save() {
            if(FilePath != "") {
                try {
                    XmlDocument xml = new XmlDocument();
                    try {
                        xml.Load(FilePath);
                    } catch {
                        xml.LoadXml(Config.XmlTemplate);
                    }
                    SetBool(xml, XmlPrefix + "AutoConfig", AutoConfig);
                    SetBool(xml, XmlPrefix + "AutoStartup", AutoStartup);
                    SetBool(xml, XmlPrefix + "BiosErrorReporting", BiosErrorReporting);
                    XmlElement xmlColor = (XmlElement) SetPath(xml, XmlPrefixColorPresets);
                    xmlColor.RemoveAll();
                    foreach(string name in ColorPreset.Keys) {
                        XmlElement node = (XmlElement) xmlColor.AppendChild(
                                xml.CreateElement(XmlElementColorPreset));
                        node.SetAttribute(XmlAttrColorPresetName, name);
                        node.InnerText = (Conv.GetColorString((int) ColorPreset[name].Zone[(int) BiosData.KbdZone.Right].ValueReverse)
                            + ":" + Conv.GetColorString((int) ColorPreset[name].Zone[(int) BiosData.KbdZone.Middle].ValueReverse)
                            + ":" + Conv.GetColorString((int) ColorPreset[name].Zone[(int) BiosData.KbdZone.Left].ValueReverse)
                            + ":" + Conv.GetColorString((int) ColorPreset[name].Zone[(int) BiosData.KbdZone.Wasd].ValueReverse))
                                .ToUpper();
                    }
                    SetUInt(xml, XmlPrefix + "EcFailLimit", (uint) EcFailLimit);
                    SetUInt(xml, XmlPrefix + "EcMonInterval", (uint) EcMonInterval);
                    SetUInt(xml, XmlPrefix + "EcMutexTimeout", (uint) EcMutexTimeout);
                    SetUInt(xml, XmlPrefix + "EcRetryLimit", (uint) EcRetryLimit);
                    SetUInt(xml, XmlPrefix + "EcWaitLimit", (uint) EcWaitLimit);
                    SetBool(xml, XmlPrefix + "FanCountdownExtendAlways", FanCountdownExtendAlways);
                    SetUInt(xml, XmlPrefix + "FanCountdownExtendInterval", (uint) FanCountdownExtendInterval);
                    SetUInt(xml, XmlPrefix + "FanCountdownExtendThreshold", (uint) FanCountdownExtendThreshold);
                    SetUInt(xml, XmlPrefix + "FanLevelMax", (uint) FanLevelMax);
                    SetUInt(xml, XmlPrefix + "FanLevelMin", (uint) FanLevelMin);
                    SetBool(xml, XmlPrefix + "FanLevelNeedManual", FanLevelNeedManual);
                    SetBool(xml, XmlPrefix + "FanLevelUseEc", FanLevelUseEc);
                    SetString(xml, XmlPrefix + "FanProgramDefault", FanProgramDefault);
                    SetString(xml, XmlPrefix + "FanProgramDefaultAlt", FanProgramDefaultAlt);
                    SetBool(xml, XmlPrefix + "FanProgramModeCheckFirst", FanProgramModeCheckFirst);
                    SetBool(xml, XmlPrefix + "FanProgramSuspend", FanProgramSuspend);
                    XmlElement xmlFan = (XmlElement) SetPath(xml, XmlPrefixFanPrograms);
                    xmlFan.RemoveAll();
                    foreach(string name in FanProgram.Keys) {
                        XmlElement node = (XmlElement) xmlFan.AppendChild(
                                xml.CreateElement(XmlElementFanProgram));
                        node.SetAttribute(XmlAttrFanProgramName, name);
                        node.AppendChild(xml.CreateElement(XmlElementFanProgramMode)).InnerText =
                            Enum.GetName(typeof(BiosData.FanMode), FanProgram[name].FanMode);
                        node.AppendChild(xml.CreateElement(XmlElementFanProgramPower)).InnerText =
                            Enum.GetName(typeof(BiosData.GpuPowerLevel), FanProgram[name].GpuPower);
                        foreach(byte temperature in FanProgram[name].Level.Keys) {
                            XmlElement level = (XmlElement) node.AppendChild(xml.CreateElement(XmlElementFanProgramLevel));
                            level.SetAttribute(XmlAttrFanProgramLevelTemperature, Conv.GetString(temperature, 2, 10));
                            level.AppendChild(xml.CreateElement(XmlElementFanProgramLevelCpu)).InnerText =
                                Conv.GetString(FanProgram[name].Level[temperature][0], 2, 10);
                            level.AppendChild(xml.CreateElement(XmlElementFanProgramLevelGpu)).InnerText =
                                Conv.GetString(FanProgram[name].Level[temperature][1], 2, 10);
                        }
                    }
                    SetString(xml, XmlPrefix + "GpuPowerDefault", GpuPowerDefault);
                    SetUInt(xml, XmlPrefix + "GpuPowerSetInterval", (uint) GpuPowerSetInterval);
                    SetBool(xml, XmlPrefix + "GuiCloseWindowExit", GuiCloseWindowExit);
                    SetBool(xml, XmlPrefix + "GuiDpiChangeResize", GuiDpiChangeResize);
                    SetBool(xml, XmlPrefix + "GuiDynamicIcon", GuiDynamicIcon);
                    SetBool(xml, XmlPrefix + "GuiDynamicIconHasBackground", GuiDynamicIconHasBackground);
                    SetBool(xml, XmlPrefix + "GuiStayOnTop", GuiStayOnTop);
                    SetUInt(xml, XmlPrefix + "GuiSysInfoFontSize", (uint) GuiSysInfoFontSize);
                    SetUInt(xml, XmlPrefix + "GuiTipDuration", (uint) GuiTipDuration);
                    SetBool(xml, XmlPrefixKeyCustomAction + "Enabled", KeyCustomActionEnabled);
                    SetString(xml, XmlPrefixKeyCustomAction + "ExecCmd", KeyCustomActionExecCmd);
                    SetString(xml, XmlPrefixKeyCustomAction + "ExecArgs", KeyCustomActionExecArgs);
                    SetBool(xml, XmlPrefixKeyCustomAction + "Minimized", KeyCustomActionMinimized);
                    SetBool(xml, XmlPrefix + "KeyToggleFanProgram", KeyToggleFanProgram);
                    SetBool(xml, XmlPrefix + "KeyToggleFanProgramCycleAll", KeyToggleFanProgramCycleAll);
                    SetBool(xml, XmlPrefix + "KeyToggleFanProgramShowGuiFirst", KeyToggleFanProgramShowGuiFirst);
                    SetBool(xml, XmlPrefix + "KeyToggleFanProgramSilent", KeyToggleFanProgramSilent);
                    SetUInt(xml, XmlPrefix + "PresetRefreshRateHigh", (uint) PresetRefreshRateHigh);
                    SetUInt(xml, XmlPrefix + "PresetRefreshRateLow", (uint) PresetRefreshRateLow);
                    XmlElement xmlTemperature = (XmlElement) SetPath(xml, XmlPrefixTemperature);
                    xmlTemperature.RemoveAll();
                    foreach(string name in TemperatureSensor.Keys) {
                        XmlElement node = (XmlElement) xmlTemperature.AppendChild(
                                xml.CreateElement(XmlElementTemperatureSensor));
                        node.SetAttribute(XmlAttrTemperatureSensorName, name);
                        node.SetAttribute(XmlAttrTemperatureSensorSource,
                            TemperatureSensor[name].Source == PlatformData.LinkType.EmbeddedController ?
                                XmlAttrTemperatureSensorSourceValueEc : XmlAttrTemperatureSensorSourceValueBios);
                        if(!TemperatureSensor[name].Use)
                            node.SetAttribute(XmlAttrTemperatureSensorUse, XmlSaveBoolFalse);
                    }
                    SetUInt(xml, XmlPrefix + "UpdateIconInterval", (uint) UpdateIconInterval);
                    SetUInt(xml, XmlPrefix + "UpdateMonitorInterval", (uint) UpdateMonitorInterval);
                    SetUInt(xml, XmlPrefix + "UpdateProgramInterval", (uint) UpdateProgramInterval);
                    XmlWriterSettings xmlWriterSettings = new XmlWriterSettings();
                    xmlWriterSettings.Encoding = new UTF8Encoding(XmlSaveBom);
                    xmlWriterSettings.Indent = true;
                    xmlWriterSettings.IndentChars = XmlSaveIndent;
                    xmlWriterSettings.NewLineHandling = NewLineHandling.Replace;
                    using(XmlWriter xmlWriter = XmlWriter.Create(FilePath, xmlWriterSettings))
                        xml.Save(xmlWriter);
                } catch {
                    App.Error("ErrConfigSave");
                }
            }
        }
        private static bool SetBool(XmlDocument xml, string node, bool value) {
            try {
                (SetPath(xml, node)).InnerText = value ? XmlSaveBoolTrue : XmlSaveBoolFalse;
                return true;
            } catch {  }
            return false;
        }
        private static XmlNode SetPath(XmlDocument xml, XmlNode parent, string path) {
            XmlNode node;
            string[] nodes = path.Trim('/').Split('/');
            if(string.IsNullOrEmpty(nodes[0]))
                return parent;
            if((node = parent.SelectSingleNode(nodes[0])) == null)
                node = parent.AppendChild(xml.CreateElement(nodes[0]));
            return SetPath(xml, node,
                path.Length > nodes[0].Length ?
                    path.Substring(nodes[0].Length + 1) : "");
        }
        private static XmlNode SetPath(XmlDocument xml, string path) {
            return SetPath(xml, (XmlNode) xml, path);
        }
        private static bool SetString(XmlDocument xml, string node, string value) {
            try {
                (SetPath(xml, node)).InnerText = value;
                return true;
            } catch {  }
            return false;
        }
        private static bool SetUInt(XmlDocument xml, string node, uint value, int padding = 1, int nbase = 10) {
            try {
                (SetPath(xml, node)).InnerText = Conv.GetString(value, padding, nbase);
                return true;
            } catch {  }
            return false;
        }
#endregion
#region Error Handling
        public static string GetError(string messageIds, Exception e = null) {
            if(Config.Locale == null)
                return "Failed to instantiate the localizable message system";
            int messageCount = 0;
            string message = "";
            foreach(string messageId in messageIds.Split('|')) {
                message += messageCount > 0 ? messageCount > 1 ? "" : ": " : "";
                if(messageId == "EXCEPTION")
                    message += e != null ? e.Message : Config.Locale.Get("ErrUnexpectedReally");
                else
                    message += Config.Locale.Get(messageId);
                messageCount++;
            }
            return message;
        }
#endregion
    }
}
