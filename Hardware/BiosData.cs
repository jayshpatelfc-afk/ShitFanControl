using System;
using System.Runtime.InteropServices;
using OmenMon.Library;
namespace OmenMon.Hardware.Bios {
    public abstract class BiosData {
#region BIOS Access Data
        protected static readonly byte[] Sign = new byte[4] {
            0x53, 0x45, 0x43, 0x55
        };
        public enum Cmd : uint {
            Default   = 0x20008,
            Keyboard  = 0x20009,
            Legacy    = 0x00001,
            GpuMode   = 0x00002
        }
        protected const string BIOS_DATA = "hpqBDataIn";
        protected const string BIOS_DATA_FIELD = "hpqBData";
        protected const string BIOS_METHOD = "hpqBIOSInt";
        protected const string BIOS_METHOD_CLASS = "hpqBIntM";
        protected const string BIOS_METHOD_INSTANCE = "ACPI\\PNP0C14\\0_0";
        protected const string BIOS_NAMESPACE = "root\\wmi";
        protected const string BIOS_RETURN_CODE_FIELD = "rwReturnCode";
#endregion
#region BIOS Control Data
        public enum Backlight : byte {
            Off = 0x64,
            On  = 0xE4
        }
        public enum FanMode : byte {
            LegacyDefault     =  0,
            LegacyPerformance =  1,
            LegacyCool        =  2,
            LegacyQuiet       =  3,
            LegacyExtreme     =  4,
            L8                =  4,
            L0                = 16,
            L5                = 17,
            L1                = 32,
            L6                = 33,
            Default           = 48,
            L2                = 48,
            Performance       = 49,
            L7                = 49,
            L3                = 64,
            Cool              = 80,
            L4                = 80
        }
        public enum FanType : byte {
            Unsupported = 0x00,
            Cpu         = 0x01,
            Gpu         = 0x02,
            Exhaust     = 0x03,
            Pump        = 0x04,
            Intake      = 0x05
        }
        public enum GpuMode : byte {
            Hybrid   = 0x00,
            Discrete = 0x01,
            Optimus  = 0x02
        }
        public enum Idle : byte {
            Off = 0x00,
            On  = 0x01
        }
        public enum KbdType : byte {
            Standard   = 0x00,
            WithNumPad = 0x01,
            TenKeyLess = 0x02,
            PerKeyRgb  = 0x03
        }
        public enum KbdZone : byte {
            Right  = 0x00,
            Middle = 0x01,
            Left   = 0x02,
            Wasd   = 0x03
        }
        public enum AdapterStatus : byte {
            NotSupported     = 0x00,
            MeetsRequirement = 0x01,
            BelowRequirement = 0x02,
            BatteryPower     = 0x03,
            NotFunctioning   = 0x04,
            Error            = 0xFF
        }
        public enum Throttling : byte {
            Unknown = 0x00,
            On      = 0x01,
            Default = 0x04
        }
        public enum ThermalPolicyVersion : byte {
            V0 = 0x00,
            V1 = 0x01,
        }
#endregion
#region BIOS Control Data - Animation Table
        [StructLayout(LayoutKind.Sequential, Pack = 1, Size = 128)]
        public struct AnimTable {
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 128)]
            public byte[] Raw;
            public AnimTable() {
                Raw = new byte[128];
            }
            public AnimTable(byte[] data) {
                Raw = new byte[128];
                Array.Copy(data, 0, Raw, 0, data.Length < 128 ? data.Length : 128);
            }
        }
#endregion
#region BIOS Control Data - Color Table
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct RgbColor {
            public byte Red, Green, Blue;
            public RgbColor(byte red, byte green, byte blue) {
                Red = red;
                Green = green;
                Blue = blue;
            }
            public RgbColor(uint value) {
                Red = (byte) (value & byte.MaxValue);
                Green = (byte) ((value >> 8) & byte.MaxValue);
                Blue = (byte) ((value >> 16) & byte.MaxValue);
            }
            public RgbColor(uint value, bool reverse) {
                Red = (byte) ((value >> 16) & byte.MaxValue);
                Green = (byte) ((value >> 8) & byte.MaxValue);
                Blue = (byte) (value & byte.MaxValue);
            }
            public uint Value { get { return (uint) (Red | ( Green << 8 ) | (Blue << 16)); } }
            public uint ValueReverse { get { return (uint) (Blue | ( Green << 8 ) | (Red << 16)); } }
        }
        public const int COLOR_TABLE_PAD = 24;
        [StructLayout(LayoutKind.Sequential, Pack = 1, Size = 128)]
        public struct ColorTable {
            public byte ZoneCount;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = COLOR_TABLE_PAD, ArraySubType = UnmanagedType.U1)]
            byte[] Padding;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
            public RgbColor[] Zone;
            public ColorTable() {
                ZoneCount = (byte) (KbdZone.GetValues(typeof(KbdZone)).Length - 1);
                Zone = new RgbColor[ZoneCount + 1];
            }
            public ColorTable(byte[] data) {
                ZoneCount = data[0];
                Zone = new RgbColor[ZoneCount + 1];
                for(int i = 0; i <= ZoneCount; i++) {
                    Zone[i] = new RgbColor(
                        data[COLOR_TABLE_PAD + 3 * i + 1],
                        data[COLOR_TABLE_PAD + 3 * i + 2],
                        data[COLOR_TABLE_PAD + 3 * i + 3]);
                }
            }
            public ColorTable(int[] color, bool reverse = false) {
                ZoneCount = (byte) (color.Length - 1);
                Zone = new RgbColor[ZoneCount + 1];
                if(ZoneCount > 3) throw new ArgumentOutOfRangeException();
                for(int i = 0; i < Zone.Length; i++)
                    Zone[i] = new BiosData.RgbColor((uint) color[i], reverse);
            }
            public ColorTable(string param) {
                ZoneCount = (byte) (KbdZone.GetValues(typeof(KbdZone)).Length - 1);
                Zone = new RgbColor[ZoneCount + 1];
                int i = 0;
                foreach(string color in param.Split(':')) {
                    if(i > 3) throw new ArgumentOutOfRangeException();
                    Zone[i] = new RgbColor(Convert.ToUInt32(color, 16), true);
                    i++;
                }
            }
        }
#endregion
#region BIOS Control Data - Fan Table
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct FanLevel {
            public byte Fan1Level, Fan2Level, Temperature;
            public FanLevel(byte fan1Level, byte fan2Level, byte temperature) {
                Fan1Level = fan1Level;
                Fan2Level = fan2Level;
                Temperature = temperature;
            }
            public FanLevel(byte[] data) {
                Fan1Level = data[0];
                Fan2Level = data[1];
                Temperature = data[2];
            }
        }
        [StructLayout(LayoutKind.Sequential, Pack = 1, Size = 128)]
        public struct FanTable {
            public byte FanCount;
            public byte LevelCount;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 14)]
            public FanLevel[] Level;
            public FanTable() {
                FanCount = (byte) 2;
                Level = new FanLevel[14];
            }
            public FanTable(byte[] data) {
                FanCount = data[0];
                LevelCount = data[1];
                Level = new FanLevel[LevelCount];
                for(int i = 0; i < LevelCount; i++) {
                    Level[i] = new FanLevel(
                        data[2 + 3 * i + 0],
                        data[2 + 3 * i + 1],
                        data[2 + 3 * i + 2]);
                }
            }
        }
#endregion
#region BIOS Control Data - Power - CPU
        [StructLayout(LayoutKind.Sequential, Pack = 1, Size = 4)]
        public struct CpuPowerData {
            public byte Limit1;
            public byte Limit2;
            public byte Limit4;
            public byte LimitWithGpu;
            public CpuPowerData() {
                Limit1 = 0xFF;
                Limit2 = 0xFF;
                Limit4 = 0xFF;
                LimitWithGpu = 0xFF;
            }
            public CpuPowerData(byte[] data) {
                Limit1 = data[0];
                Limit2 = data[1];
                Limit4 = data[2];
                LimitWithGpu = data[3];
            }
        }
#endregion
#region BIOS Control Data - Power - GPU
        public enum GpuCustomTgp : byte {
            Off = 0x00,
            On  = 0x01
        }
        public enum GpuDState : byte {
            D1 = 0x01,
            D2 = 0x02,
            D3 = 0x03,
            D4 = 0x04,
            D5 = 0x05
        }
        public enum GpuPpab : byte {
            Off = 0x00,
            On  = 0x01
        }
        public enum GpuPowerLevel : byte {
            Minimum = 0x00,
            Medium  = 0x01,
            Maximum = 0x02
        }
        [StructLayout(LayoutKind.Sequential, Pack = 1, Size = 4)]
        public struct GpuPowerData {
            public GpuCustomTgp CustomTgp;
            public GpuPpab Ppab;
            public GpuDState DState;
            public byte PeakTemperature;
            public GpuPowerData() {
                CustomTgp = GpuCustomTgp.Off;
                Ppab = GpuPpab.Off;
                DState = GpuDState.D1;
                PeakTemperature = 0;
            }
            public GpuPowerData(GpuPowerLevel Level) {
                CustomTgp = Level == GpuPowerLevel.Minimum ? GpuCustomTgp.Off : GpuCustomTgp.On;
                Ppab = Level == GpuPowerLevel.Maximum ? GpuPpab.On : GpuPpab.Off;
                DState = GpuDState.D1;
                PeakTemperature = 0;
            }
            public GpuPowerData(byte[] data) {
                CustomTgp = (GpuCustomTgp) data[0];
                Ppab = (GpuPpab) data[1];
                DState = (GpuDState) data[2];
                PeakTemperature = data[3];
            }
        }
#endregion
#region BIOS Control Data - System Design Data
        public enum SysBiosOc : byte {
            NotSupported = 0x00,
            Supported    = 0x01
        }
        [Flags]
        public enum SysGpuModeSwitch : byte {
            Unset0     = 0x01,
            Unset1     = 0x02,
            Supported4 = 0x04,
            Supported8 = 0x08,
            Unset4     = 0x10,
            Unset5     = 0x20,
            Unset6     = 0x40,
            Unset7     = 0x80
        }
        [Flags]
        public enum SysSupportFlags : byte {
            SwFanCtl          = 0x01,
            ExtremeMode       = 0x02,
            ExtremeModeUnlock = 0x04
        }
        [Flags]
        public enum SysStatusFlags : ushort {
            Unset0        = 0x0001,
            Unknown1      = 0x0002,
            Unknown2      = 0x0004,
            BiosPerfPpab3 = 0x0008,
            Ppab4         = 0x0010,
            Unknown5      = 0x0020,
            BiosPerf6     = 0x0040,
            BiosPerf7     = 0x0080,
            Ppab8         = 0x0100,
            Unset9        = 0x0200,
            UnsetA        = 0x0400,
            UnsetB        = 0x0800,
            UnsetC        = 0x1000,
            UnsetD        = 0x2000,
            UnsetE        = 0x4000,
            UnsetF        = 0x8000
        }
        [StructLayout(LayoutKind.Sequential, Pack = 1, Size = 128)]
        public struct SystemData {
            public SysStatusFlags StatusFlags;
            public byte Unknown2;
            public ThermalPolicyVersion ThermalPolicy;
            public SysSupportFlags SupportFlags;
            public byte DefaultCpuPowerLimit4;
            public SysBiosOc BiosOc;
            public SysGpuModeSwitch GpuModeSwitch;
            public byte DefaultCpuPowerLimitWithGpu;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 119)]
            public byte[] RawBlock;
            public SystemData(byte[] data) {
                StatusFlags = (SysStatusFlags) (ushort) (data[1] << 8 | data[0]);
                Unknown2 = data[2];
                ThermalPolicy = (ThermalPolicyVersion) data[3];
                SupportFlags = (SysSupportFlags) data[4];
                DefaultCpuPowerLimit4 = data[5];
                BiosOc = (SysBiosOc) data[6];
                GpuModeSwitch = (SysGpuModeSwitch) data[7];
                DefaultCpuPowerLimitWithGpu = data[8];
                RawBlock = new byte[119];
                Array.Copy(data, 9, RawBlock, 0, data.Length < 128 ? data.Length - 9 : 119);
            }
        }
#endregion
    }
}
