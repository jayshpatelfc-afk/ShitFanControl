using System;
using System.Collections.Generic;
using OmenMon.Hardware.Bios;
using OmenMon.Library;
namespace OmenMon.Hardware.Platform {
#region Data
    public class FanProgramData {
        public BiosData.FanMode FanMode;
        public BiosData.GpuPowerLevel GpuPower;
        public SortedDictionary<byte, byte[]> Level;
        public string Name;
        public FanProgramData(
            string name,
            BiosData.FanMode fanMode,
            BiosData.GpuPowerLevel gpuPower,
            SortedDictionary<byte, byte[]> level) {
            this.Name = name;
            this.FanMode = fanMode;
            this.GpuPower = gpuPower;
            this.Level = level;
        }
    }
#endregion
    public class FanProgram {
#region Variables & Initialization
        public enum Severity {
            Verbose,
            Notice,
            Important
        }
        private Action<FanProgram.Severity, string> Callback;
        private BiosData.GpuPowerData GpuPowerData;
        public bool IsAlternate { get; private set; }
        public bool IsEnabled { get; private set; }
        public bool IsSuspended { get; private set; }
        private BiosData.FanMode LastFanMode;
        private BiosData.GpuPowerData LastGpuPowerData;
        private List<byte> Levels;
        private string Name;
        private Platform Platform;
        public FanProgram(
            Platform platform,
            Action<FanProgram.Severity, string> callback) {
            this.Callback = callback;
            this.GpuPowerData = default(BiosData.GpuPowerData);
            this.IsAlternate = false;
            this.IsEnabled = false;
            this.IsSuspended = false;
            this.LastFanMode = BiosData.FanMode.Default;
            this.LastGpuPowerData = default(BiosData.GpuPowerData);
            this.Levels = new List<byte>();
            this.Name = "";
            this.Platform = platform;
        }
#endregion
#region Public Methods
        public string GetName() {
            return this.Name;
        }
        public bool Resume() {
            if(!this.IsEnabled || !this.IsSuspended)
                return false;
            this.IsSuspended = false;
            Update();
            return true;
        }
        public bool Run(string name, bool isAlternate = false) {
            if(!Setup(name))
                return false;
            if(Config.FanLevelNeedManual)
                Platform.Fans.SetManual(true);
            this.IsAlternate = isAlternate;
            this.IsEnabled = true;
            this.LastFanMode = Platform.Fans.GetMode();
            this.LastGpuPowerData = Platform.System.GetGpuPower();
            Update();
            return true;
        }
        public bool Suspend() {
            if(!this.IsEnabled || this.IsSuspended)
                return false;
            this.IsSuspended = true;
            SetFanLevel(new byte[] { Byte.MaxValue, Byte.MaxValue } );
            if(Config.FanLevelNeedManual)
                Platform.Fans.SetManual(false);
            UpdateFanMode(true, this.LastFanMode);
            UpdateGpuPower(true, this.LastGpuPowerData);
            return true;
        }
        public bool Terminate() {
            if(!this.IsEnabled)
                return false;
            SetFanLevel(new byte[] { Byte.MaxValue, Byte.MaxValue } );
            if(Config.FanLevelNeedManual)
                Platform.Fans.SetManual(false);
            UpdateFanMode(true, this.LastFanMode);
            UpdateGpuPower(true, this.LastGpuPowerData);
            this.IsAlternate = false;
            this.IsEnabled = false;
            this.IsSuspended = false;
            Reset();
            Status(Severity.Notice, Config.Locale.Get(Config.L_PROG + "End"));
            return true;
        }
        public bool Update() {
            if(!this.IsEnabled || this.IsSuspended)
                return false;
            byte temperature = Platform.GetMaxTemperature(true);
            byte level = GetTemperatureLevel(temperature);
            byte[] fans = GetFanLevel(level);
            Status(Severity.Notice,
                Config.Locale.Get(Config.L_PROG + "T") + Config.Locale.Get(Config.L_PROG + "SubMax") + " "
                + Conv.GetString(temperature, 2, 10) + Config.Locale.Get(Config.L_UNIT + "Temperature") + " "
                + Config.Locale.Get(Config.L_PROG + "Lvl") + " " + Conv.GetString(level, 2, 10) + " "
                + Config.Locale.Get(Config.L_PROG + "Fans") + " "
                + Conv.GetString(fans[0], 2, 10) + ", " + Conv.GetString(fans[1], 2, 10));
            SetFanLevel(fans);
            UpdateFanMode(!Config.FanProgramModeCheckFirst);
            UpdateGpuPower();
            if(Config.FanProgramModeCheckFirst)
                UpdateCountdown();
            return true;
        }
#endregion
#region Private Methods
        private byte[] GetFanLevel(byte level) {
            return Config.FanProgram[this.Name].Level[level];
        }
        private byte GetTemperatureLevel(byte temperature) {
            int value;
            if((value = Levels.BinarySearch(temperature)) >= 0)
                return this.Levels[value];
            else
                return this.Levels[~value - 1];
        }
        private void Reset() {
            this.GpuPowerData = default(BiosData.GpuPowerData);
            this.LastFanMode = BiosData.FanMode.Default;
            this.Levels = new List<byte>();
        }
        private void SetFanLevel(byte[] level) {
            this.Platform.Fans.SetLevels(level);
        }
        private bool Setup(string name) {
            if(!Config.FanProgram.ContainsKey(name))
                return false;
            this.Name = name;
            this.Levels = new List<byte>(Config.FanProgram[this.Name].Level.Keys);
            this.GpuPowerData = new BiosData.GpuPowerData(Config.FanProgram[this.Name].GpuPower);
            return true;
        }
        private void Status(Severity severity, string message) {
            Callback(severity, message);
        }
        public void UpdateCountdown(bool forceUpdate = false, bool skipZero = false) {
            int countdown = 1;
            if(!forceUpdate)
                countdown = this.Platform.Fans.GetCountdown();
            if(skipZero && countdown == 0)
                return;
            if(forceUpdate
                || countdown
                    < (Config.UpdateProgramInterval
                        + Config.FanCountdownExtendThreshold))
               this.Platform.Fans.SetCountdown(Config.FanCountdownExtendInterval);
        }
        private void UpdateFanMode(
            bool forceUpdate = false,
            BiosData.FanMode? mode = null) {
            if(mode == null)
                mode = Config.FanProgram[this.Name].FanMode;
            if(forceUpdate
                || this.Platform.Fans.GetMode() != mode)
                this.Platform.Fans.SetMode((BiosData.FanMode) mode);
        }
        private void UpdateGpuPower(
            bool forceUpdate = false,
            BiosData.GpuPowerData? power = null) {
            if(power == null)
                power = this.GpuPowerData;
            if(forceUpdate
                || this.Platform.System.GetGpuCustomTgp() != this.GpuPowerData.CustomTgp
                || this.Platform.System.GetGpuPpab() != this.GpuPowerData.Ppab)
                this.Platform.System.SetGpuPower((BiosData.GpuPowerData) power);
        }
#endregion
    }
}
