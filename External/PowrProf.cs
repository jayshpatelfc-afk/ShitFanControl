using System;
using System.Runtime.InteropServices;
namespace OmenMon.External {
    public class PowrProf {
#region Microsoft Power Profile Helper DLL Data
        public const uint DEVICE_NOTIFY_CALLBACK    = 0x0002;
        public const uint PBT_APMPOWERSTATUSCHANGE  = 0x000A;
        public const uint PBT_APMRESUMEAUTOMATIC    = 0x0012;
        public const uint PBT_APMRESUMESUSPEND      = 0x0007;
        public const uint PBT_APMSUSPEND            = 0x0004;
        public const uint PBT_POWERSETTINGCHANGE    = 0x8013;
        public delegate uint DeviceNotifyCallbackRoutine(IntPtr Context, uint Type, IntPtr Setting);
        [StructLayout(LayoutKind.Sequential)]
        public struct DEVICE_NOTIFY_SUBSCRIBE_PARAMETERS {
            public DeviceNotifyCallbackRoutine Callback;
            public IntPtr Context;
        }
#endregion
#region Microsoft Power Profile Helper DLL Imports
        public const string DllName = "powrprof.dll";
        [DllImport(DllName, CallingConvention = CallingConvention.Winapi)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        public static extern uint PowerRegisterSuspendResumeNotification(
            uint Flags,
            ref DEVICE_NOTIFY_SUBSCRIBE_PARAMETERS Recipient,
            ref IntPtr RegistrationHandle);
        [DllImport(DllName, CallingConvention = CallingConvention.Winapi)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        public static extern uint PowerUnregisterSuspendResumeNotification(
            IntPtr RegistrationHandle);
#endregion
    }
}
