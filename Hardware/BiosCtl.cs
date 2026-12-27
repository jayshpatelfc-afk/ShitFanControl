using System;
using System.Text;
using OmenMon.Library;
namespace OmenMon.Hardware.Bios {
#region Interface
    public interface IBiosCtl : IBios {
        public BiosData.AnimTable GetAnimTable();
        public void SetAnimTable(BiosData.AnimTable data);
        public BiosData.Backlight GetBacklight();
        public void SetBacklight(BiosData.Backlight value);
        public void SetBacklight(bool value);
        public BiosData.ColorTable GetColorTable();
        public void SetColorTable(BiosData.ColorTable data);
        public BiosData.AdapterStatus GetAdapter();
        public string GetBornDate();
        public BiosData.KbdType GetKbdType();
        public BiosData.SystemData GetSystem();
        public bool HasBacklight();
        public byte HasMemoryOverclock();
        public byte HasOverclock();
        public byte HasUndervoltBios();
        public void SetCpuPower(BiosData.CpuPowerData data);
        public void SetCpuPower1(byte value);
        public void SetCpuPower4(byte value);
        public void SetCpuPowerWithGpu(byte value);
        public BiosData.GpuMode GetGpuMode();
        public void SetGpuMode(BiosData.GpuMode value);
        public BiosData.GpuPowerData GetGpuPower();
        public void SetGpuPower(BiosData.GpuPowerData data);
        public void SetGpuPower(BiosData.GpuPowerLevel value);
        public void SetIdle(BiosData.Idle value);
        public void SetIdle(bool value);
        public void SetMemoryXmp(bool value);
        public byte GetFanCount();
        public byte GetFanType();
        public byte[] GetFanLevel();
        public void SetFanLevel(byte[] data);
        public void SetFanMode(BiosData.FanMode value);
        public BiosData.FanTable GetFanTable();
        public void SetFanTable(BiosData.FanTable data);
        public bool GetMaxFan();
        public void SetMaxFan(bool value);
        public byte GetTemperature();
        public BiosData.Throttling GetThrottling();
    }
#endregion
    public class BiosCtl : Bios, IBiosCtl {
#region Initialization & Disposal Methods
        private static readonly BiosCtl instance = new BiosCtl();
        protected BiosCtl() { }
        public new static BiosCtl Instance {
            get { return instance; }
        }
#endregion
#region Backlight Control Methods
        public AnimTable GetAnimTable() {
            byte[] outData;
            Check(Send(Cmd.Keyboard, 0x06, new byte[4] {0x00, 0x00, 0x00, 0x00}, 128, out outData));
            return new AnimTable(outData);
        }
        public void SetAnimTable(AnimTable data) {
            Check(Send(Cmd.Keyboard, 0x07, Conv.GetByteArray(data)));
        }
        public Backlight GetBacklight() {
            byte[] outData;
            Check(Send(Cmd.Keyboard, 0x04, new byte[4] {0x00, 0x00, 0x00, 0x00}, 4, out outData));
            return (Backlight) outData[0];
        }
        public void SetBacklight(Backlight value) {
            Check(Send(Cmd.Keyboard, 0x05, new byte[4] {(byte) value, 0x00, 0x00, 0x00}));
        }
        public void SetBacklight(bool value) {
            SetBacklight(value ? Backlight.On : Backlight.Off);
        }
        public ColorTable GetColorTable() {
            byte[] outData;
            Check(Send(Cmd.Keyboard, 0x02, new byte[4] {0x00, 0x00, 0x00, 0x00}, 128, out outData));
            return new ColorTable(outData);
        }
        public void SetColorTable(ColorTable data) {
            Check(Send(Cmd.Keyboard, 0x03, Conv.GetByteArray(data)));
        }
#endregion
#region Capability Query Methods
        public AdapterStatus GetAdapter() {
            byte[] outData;
            Check(Send(Cmd.Legacy, 0x0F, new byte[4] {0x00, 0x00, 0x00, 0x00}, 4, out outData));
            return (AdapterStatus) (byte) outData[0];
        }
        public string GetBornDate() {
            byte[] outData;
            Check(Send(Cmd.Legacy, 0x10, null, 128, out outData));
            return System.Text.Encoding.ASCII.GetString(outData, 0, 8);
        }
        public KbdType GetKbdType() {
            byte[] outData;
            Send(Cmd.Default, 0x2B, new byte[4] {0x00, 0x00, 0x00, 0x00}, 4, out outData);
            return (KbdType) outData[0];
        }
        public SystemData GetSystem() {
            byte[] outData;
            Check(Send(Cmd.Default, 0x28, null, 128, out outData));
            return new SystemData(outData);
        }
        public bool HasBacklight() {
            byte[] outData;
            Send(Cmd.Keyboard, 0x01, new byte[4] {0x00, 0x00, 0x00, 0x00}, 4, out outData);
            return Conv.GetBit(outData[0], 0);
        }
        public byte HasMemoryOverclock() {
            byte[] outData;
            Send(Cmd.Default, 0x18, new byte[4] {0x00, 0x00, 0x00, 0x00}, 128, out outData);
            return outData[2];
        }
        public byte HasOverclock() {
            byte[] outData;
            Send(Cmd.Default, 0x35, new byte[4] {0x00, 0x00, 0x00, 0x00}, 128, out outData);
            return outData[2];
        }
        public byte HasUndervoltBios() {
            byte[] outData;
            Send(Cmd.Default, 0x35, new byte[4] {0x00, 0x00, 0x00, 0x00}, 128, out outData);
            return outData[2];
        }
#endregion
#region Performance Control Methods
        public void SetCpuPower(CpuPowerData data) {
            Check(Send(Cmd.Default, 0x29, Conv.GetByteArray(data)));
        }
        public void SetCpuPower1(byte value) {
            CpuPowerData data = new CpuPowerData();
            data.Limit1 = value;
            data.Limit2 = value;
            SetCpuPower(data);
        }
        public void SetCpuPower4(byte value) {
            CpuPowerData data = new CpuPowerData();
            data.Limit4 = value;
            SetCpuPower(data);
        }
        public void SetCpuPowerWithGpu(byte value) {
            CpuPowerData data = new CpuPowerData();
            data.LimitWithGpu = value;
            SetCpuPower(data);
        }
        public GpuMode GetGpuMode() {
            byte[] outData;
            Send(Cmd.Legacy, 0x52, null, 4, out outData);
            return (GpuMode) outData[0];
        }
        public void SetGpuMode(GpuMode value) {
            Check(Send(Cmd.GpuMode, 0x52, new byte[4] {(byte) value, 0x00, 0x00, 0x00}));
        }
        public GpuPowerData GetGpuPower() {
            byte[] outData;
            Check(Send(Cmd.Default, 0x21, new byte[4] {0x00, 0x00, 0x00, 0x00}, 4, out outData));
            return new GpuPowerData(outData);
        }
        public void SetGpuPower(GpuPowerData data) {
            Check(Send(Cmd.Default, 0x22, Conv.GetByteArray(data)));
        }
        public void SetGpuPower(GpuPowerLevel value) {
            SetGpuPower(new GpuPowerData(value));
        }
        public void SetIdle(Idle value) {
            byte[] outData;
            Check(Send(Cmd.Default, 0x31, new byte[4] {(byte) value, 0x00, 0x00, 0x00}, 4, out outData));
        }
        public void SetIdle(bool value) {
            SetIdle(value ? Idle.On : Idle.Off);
        }
        public void SetMemoryXmp(bool value) {
            Check(Send(Cmd.Default, 0x19, new byte[4] {value ? (byte) 0x01 : (byte) 0x00, 0x00, 0x00, 0x00}));
        }
#endregion
#region Thermal Control Methods
        public byte GetFanCount() {
            byte[] outData;
            Check(Send(Cmd.Default, 0x10, new byte[4] {0x00, 0x00, 0x00, 0x00}, 4, out outData));
            return outData[0];
        }
        public byte GetFanType() {
            byte[] outData;
            Check(Send(Cmd.Default, 0x2C, new byte[4] {0x00, 0x00, 0x00, 0x00}, 128, out outData));
            return outData[0];
        }
        public byte[] GetFanLevel() {
            byte[] outData;
            Check(Send(Cmd.Default, 0x2D, new byte[4] {0x00, 0x00, 0x00, 0x00}, 128, out outData));
            return new byte[2] {outData[0], outData[1]};
        }
        public void SetFanLevel(byte[] data) {
            Check(Send(Cmd.Default, 0x2E, new byte[4] {(byte) data[0], (byte) data[1], 0x00, 0x00}), true);
        }
        public void SetFanMode(FanMode value) {
            Check(Send(Cmd.Default, 0x1A, new byte[4] {0xFF, (byte) value, 0x00, 0x00}));
        }
        public FanTable GetFanTable() {
            byte[] outData;
            Check(Send(Cmd.Default, 0x2F, new byte[4] {0x00, 0x00, 0x00, 0x00}, 128, out outData));
            return new FanTable(outData);
        }
        public void SetFanTable(FanTable data) {
            Check(Send(Cmd.Default, 0x32, Conv.GetByteArray(data)));
        }
        public bool GetMaxFan() {
            byte[] outData;
            Check(Send(Cmd.Default, 0x26, new byte[4] {0x00, 0x00, 0x00, 0x00}, 4, out outData));
            return Conv.GetBit(outData[0], 0);
        }
        public void SetMaxFan(bool value) {
            Check(Send(Cmd.Default, 0x27, new byte[4] {value ? (byte) 0x01 : (byte) 0x00, 0x00, 0x00, 0x00}));
        }
        public byte GetTemperature() {
            byte[] outData;
            Check(Send(Cmd.Default, 0x23, new byte[4] {0x01, 0x00, 0x00, 0x00}, 4, out outData));
            return outData[0];
        }
        public Throttling GetThrottling() {
            byte[] outData;
            Send(Cmd.Default, 0x35, new byte[4] {0x00, 0x04, 0x00, 0x00}, 128, out outData);
            return (Throttling) outData[1];
        }
#endregion
    }
}
