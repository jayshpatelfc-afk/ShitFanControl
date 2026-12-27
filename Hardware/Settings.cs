using System;
using System.Collections.Generic;
using System.Windows.Forms;
using OmenMon.Hardware.Bios;
using OmenMon.Library;
namespace OmenMon.Hardware.Platform {
    public interface ISettings {
        public bool IsFullPower();
        public Nullable<BiosData.GpuMode> GpuMode { get; }
        public Nullable<BiosData.GpuPowerData> GpuPower { get; }
        public Nullable<BiosData.SystemData> SystemData { get; }
        public BiosData.AdapterStatus GetAdapterStatus();
        public string GetBornDate();
        public byte GetDefaultCpuPowerLimit4();
        public BiosData.SystemData GetSystemData();
        public BiosData.Throttling GetThrottling();
        public BiosData.GpuMode GetGpuMode(bool forceUpdate = false);
        public bool GetGpuModeSupport();
        public void SetGpuMode(BiosData.GpuMode value);
        public BiosData.GpuCustomTgp GetGpuCustomTgp(bool forceUpdate = false);
        public BiosData.GpuDState GetGpuDState(bool forceUpdate = false);
        public BiosData.GpuPpab GetGpuPpab(bool forceUpdate = false);
        public BiosData.GpuPowerData GetGpuPower(bool forceUpdate = false);
        public void SetGpuPower(BiosData.GpuPowerData value);
        public BiosData.Backlight GetKbdBacklight();
        public bool GetKbdBacklightSupport();
        public void SetKbdBacklight(bool flag);
        public void SetKbdBacklight(BiosData.Backlight value);
        public BiosData.ColorTable GetKbdColor();
        public bool GetKbdColorSupport();
        public void SetKbdColor(BiosData.ColorTable value);
        public BiosData.KbdType GetKbdType();
        public Dictionary<string, string> BaseBoard { get; }
        public string GetManufacturer();
        public string GetProduct();
        public string GetSerial();
        public string GetVersion();
    }
    public class Settings : ISettings {
        public const string WMI_BASEBOARD_MANUFACTURER = "Manufacturer";
        public const string WMI_BASEBOARD_PRODUCT = "Product";
        public const string WMI_BASEBOARD_SERIAL = "SerialNumber";
        public const string WMI_BASEBOARD_VERSION = "Version";
        public Dictionary<string, string> BaseBoard { get; private set; }
        private Nullable<bool> KbdBacklightSupport;
        private Nullable<bool> KbdColorSupport;
        private string BornDate;
        public Nullable<BiosData.GpuMode> GpuMode { get; private set; }
        public Nullable<BiosData.GpuPowerData> GpuPower { get; private set; }
        public Nullable<BiosData.KbdType> KbdType { get; private set; }
        public Nullable<BiosData.SystemData> SystemData { get; private set; }
        public Settings() {
            this.BornDate = "";
            this.GpuMode = null;
            this.GpuPower = null;
            this.SystemData = null;
            using WmiInfo wmiInfo = new WmiInfo();
            this.BaseBoard = wmiInfo.GetBaseBoard();
            if(!this.BaseBoard.ContainsKey(WMI_BASEBOARD_MANUFACTURER))
                this.BaseBoard[WMI_BASEBOARD_MANUFACTURER] = "?";
            if(!this.BaseBoard.ContainsKey(WMI_BASEBOARD_PRODUCT))
                this.BaseBoard[WMI_BASEBOARD_PRODUCT] = "?";
            if(!this.BaseBoard.ContainsKey(WMI_BASEBOARD_SERIAL))
                this.BaseBoard[WMI_BASEBOARD_SERIAL] = "?";
            if(!this.BaseBoard.ContainsKey(WMI_BASEBOARD_VERSION))
                this.BaseBoard[WMI_BASEBOARD_VERSION] = "?";
        }
        public bool IsFullPower() {
            return SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Online;
        }
        public BiosData.AdapterStatus GetAdapterStatus() {
            return Hw.BiosGet<BiosData.AdapterStatus>(Hw.Bios.GetAdapter);
        }
        public string GetBornDate() {
            if(this.BornDate == "")
                this.BornDate = Hw.BiosGet(Hw.Bios.GetBornDate);
            return this.BornDate;
        }
        public byte GetDefaultCpuPowerLimit4() {
            return GetSystemData().DefaultCpuPowerLimit4;
        }
        public BiosData.GpuCustomTgp GetGpuCustomTgp(bool forceUpdate = false) {
            return GetGpuPower(forceUpdate).CustomTgp;
        }
        public BiosData.GpuDState GetGpuDState(bool forceUpdate = false) {
            return GetGpuPower(forceUpdate).DState;
        }
        public BiosData.GpuMode GetGpuMode(bool forceUpdate = false) {
            if(forceUpdate || this.GpuMode == null)
                this.GpuMode = Hw.BiosGet<BiosData.GpuMode>(Hw.Bios.GetGpuMode);
            return (BiosData.GpuMode) this.GpuMode;
        }
        public bool GetGpuModeSupport() {
            return ((byte) (GetSystemData().GpuModeSwitch &
                (BiosData.SysGpuModeSwitch.Supported4 | BiosData.SysGpuModeSwitch.Supported8)) != 0);
        }
        public void SetGpuMode(BiosData.GpuMode value) {
            Hw.BiosSet<BiosData.GpuMode>(Hw.Bios.SetGpuMode, value);
        }
        public BiosData.GpuPowerData GetGpuPower(bool forceUpdate = false) {
            if(forceUpdate || this.GpuPower == null)
                this.GpuPower = Hw.BiosGet<BiosData.GpuPowerData>(Hw.Bios.GetGpuPower);
            return (BiosData.GpuPowerData) this.GpuPower;
        }
        public void SetGpuPower(BiosData.GpuPowerData value) {
            Hw.BiosSetStruct(Hw.Bios.SetGpuPower, value);
        }
        public BiosData.GpuPpab GetGpuPpab(bool forceUpdate = false) {
            return GetGpuPower(forceUpdate).Ppab;
        }
        public BiosData.Backlight GetKbdBacklight() {
            return Hw.BiosGet<BiosData.Backlight>(Hw.Bios.GetBacklight);
        }
        public bool GetKbdBacklightSupport() {
            if(this.KbdBacklightSupport == null)
                this.KbdBacklightSupport =
                    GetKbdType() != BiosData.KbdType.PerKeyRgb
                    && Hw.BiosGet<bool>(Hw.Bios.HasBacklight);
            return (bool) this.KbdBacklightSupport;
        }
        public void SetKbdBacklight(BiosData.Backlight value) {
            Hw.BiosSet(Hw.Bios.SetBacklight, value);
        }
        public void SetKbdBacklight(bool flag) {
            Hw.BiosSet(Hw.Bios.SetBacklight, flag ?
               BiosData.Backlight.On : BiosData.Backlight.Off);
        }
        public BiosData.ColorTable GetKbdColor() {
            return Hw.BiosGetStruct<BiosData.ColorTable>(Hw.Bios.GetColorTable);
        }
        public bool GetKbdColorSupport() {
            if(this.KbdColorSupport == null)
                if((bool) (this.KbdColorSupport = GetKbdBacklightSupport()))
                    this.KbdColorSupport = GetKbdColor().ZoneCount == 3;
            return (bool) this.KbdColorSupport;
        }
        public void SetKbdColor(BiosData.ColorTable value) {
            Hw.BiosSetStruct(Hw.Bios.SetColorTable, value);
        }
        public BiosData.KbdType GetKbdType() {
            if(this.KbdType == null)
                this.KbdType = Hw.BiosGet<BiosData.KbdType>(Hw.Bios.GetKbdType);
            return (BiosData.KbdType) this.KbdType;
        }
        public string GetManufacturer() {
            return this.BaseBoard[WMI_BASEBOARD_MANUFACTURER];
        }
        public string GetProduct() {
            return this.BaseBoard[WMI_BASEBOARD_PRODUCT];
        }
        public string GetSerial() {
            return this.BaseBoard[WMI_BASEBOARD_SERIAL];
        }
        public BiosData.SystemData GetSystemData() {
            if(this.SystemData == null)
                this.SystemData = Hw.BiosGetStruct<BiosData.SystemData>(Hw.Bios.GetSystem);
            return (BiosData.SystemData) this.SystemData;
        }
        public BiosData.Throttling GetThrottling() {
            return Hw.BiosGet<BiosData.Throttling>(Hw.Bios.GetThrottling);
        }
        public string GetVersion() {
            return this.BaseBoard[WMI_BASEBOARD_VERSION];
        }
    }
}
