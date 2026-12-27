using System;
using OmenMon.Hardware.Bios;
using OmenMon.Hardware.Ec;
using OmenMon.Library;
namespace OmenMon.Hardware.Platform {
#region Interface
    public interface IFanArray {
        public IFan[] Fan { get; }
        public int GetCountdown();
        public void SetCountdown(int countdown);
        public byte[] GetLevels();
        public void SetLevels(byte[] levels);
        public bool GetMax();
        public void SetMax(bool flag);
        public bool GetManual();
        public void SetManual(bool flag);
        public BiosData.FanMode GetMode();
        public void SetMode(BiosData.FanMode mode);
        public bool GetOff();
        public void SetOff(bool flag);
    }
#endregion
#region Implementation
    public class FanArray : IFanArray {
        public IFan[] Fan { get; private set; }
        protected IPlatformReadWriteComponent Countdown;
        protected IPlatformReadWriteComponent Manual;
        protected IPlatformReadWriteComponent Mode;
        protected IPlatformReadWriteComponent Switch;
        public FanArray(
            IFan[] fan,
            IPlatformReadWriteComponent fanCountdown,
            IPlatformReadWriteComponent fanManual,
            IPlatformReadWriteComponent fanMode,
            IPlatformReadWriteComponent fanSwitch) {
            this.Fan = new IFan[PlatformData.FanCount];
            this.Fan[0] = fan[0];
            this.Fan[1] = fan[1];
            this.Countdown = fanCountdown;
            this.Manual = fanManual;
            this.Mode = fanMode;
            this.Switch = fanSwitch;
        }
        public int GetCountdown() {
            this.Countdown.Update();
            return this.Countdown.GetValue();
        }
        public void SetCountdown(int countdown) {
            this.Countdown.SetValue(countdown);
        }
        public byte[] GetLevels() {
            return Hw.BiosGet(Hw.Bios.GetFanLevel);
        }
        public void SetLevels(byte[] levels) {
            if(Config.FanLevelNeedManual)
                this.SetManual(true);
            if(Config.FanLevelUseEc) {
                for(int i = 0; i < levels.Length; i++)
                    this.Fan[i].SetLevel(levels[i]);
            } else {
                try {
                    Hw.BiosSet(Hw.Bios.SetFanLevel, levels);
                } catch {
                }
            }
        }
        public bool GetManual() {
            return this.Manual.GetValue() == (byte) PlatformData.FanManual.On;
        }
        public void SetManual(bool flag) {
            this.Manual.SetValue(flag ?
                (byte) PlatformData.FanManual.On : (byte) PlatformData.FanManual.Off);
        }
        public bool GetMax() {
            return Hw.BiosGet<bool>(Hw.Bios.GetMaxFan);
        }
        public void SetMax(bool flag) {
            Hw.BiosSet(Hw.Bios.SetMaxFan, flag);
        }
        public BiosData.FanMode GetMode() {
            this.Mode.Update();
            return (BiosData.FanMode) this.Mode.GetValue();
        }
        public void SetMode(BiosData.FanMode mode) {
            Hw.BiosSet<BiosData.FanMode>(Hw.Bios.SetFanMode, mode);
        }
        public bool GetOff() {
            this.Switch.Update();
            return ((PlatformData.FanSwitch) this.Switch.GetValue()) == PlatformData.FanSwitch.Off;
        }
        public void SetOff(bool flag) {
            this.Switch.SetValue(flag ?
                (int) PlatformData.FanSwitch.Off : (int) PlatformData.FanSwitch.On);
        }
#endregion
    }
}
