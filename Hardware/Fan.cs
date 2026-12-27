using System;
using OmenMon.Hardware.Bios;
using OmenMon.Hardware.Ec;
using OmenMon.Library;
namespace OmenMon.Hardware.Platform {
#region Interface
    public interface IFan {
        public BiosData.FanType GetFanType();
        public int GetLevel();
        public int GetRate();
        public int GetSpeed();
        public void SetLevel(int level);
        public void SetRate(int rate);
    }
#endregion
    public class Fan : IFan {
#region Implementation
        protected BiosData.FanType FanType;
        protected IPlatformReadWriteComponent Level;
        protected IPlatformReadComponent RateRead;
        protected IPlatformWriteComponent RateWrite;
        protected IPlatformReadComponent Speed;
        public Fan(
            BiosData.FanType type,
            IPlatformReadWriteComponent level,
            IPlatformReadComponent rateRead,
            IPlatformWriteComponent rateWrite,
            IPlatformReadComponent speed) {
            this.FanType = type;
            this.Level = level;
            this.RateRead = rateRead;
            this.RateRead.SetConstraint(Config.MaxBelievablePercent);
            this.RateWrite = rateWrite;
            this.Speed = speed;
            this.Speed.SetConstraint(Config.FanLevelMax * (100 + Config.MaxBelievableFanSpeedPercentOverMax));
        }
        public virtual BiosData.FanType GetFanType() {
            return this.FanType;
        }
        public virtual int GetLevel() {
            return Hw.BiosGet(Hw.Bios.GetFanLevel)[(int) this.FanType - 1];
        }
        public virtual int GetRate() {
            this.RateRead.Update();
            return this.RateRead.GetValue();
        }
        public virtual int GetSpeed() {
            this.Speed.Update();
            return this.Speed.GetValue();
        }
        public virtual void SetLevel(int level) {
            this.Level.SetValue(level);
        }
        public virtual void SetRate(int rate) {
            this.RateWrite.SetValue(rate);
        }
#endregion
    }
}
