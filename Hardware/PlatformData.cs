using System;
namespace OmenMon.Hardware.Platform {
    public abstract class PlatformData {
        [Flags]
        public enum AccessType {
            None =  0x00,
            Read =  0x01,
            Write = 0x02
        }
        public enum DataSize {
            Byte =  0x000000FF,
            Word =  0x0000FFFF
        }
        public const int FanCount = 2;
        public enum FanManual : byte {
            Off = 0x00,
            On  = 0x06
        }
        public enum FanSwitch : byte {
            On  = 0x00,
            Off = 0x02
        }
        public enum LinkType {
            EmbeddedController,
            WmiBios
        }
        public enum ValueTrend {
            Descending = -1,
            Unchanged  =  0,
            Ascending  =  1
        }
    }
}
