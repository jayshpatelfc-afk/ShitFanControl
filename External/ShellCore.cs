using System;
using System.Runtime.InteropServices;
namespace OmenMon.External {
    public class ShellCore {
#region Windows Shell API Data
        public enum PROCESS_DPI_AWARENESS {
            PROCESS_DPI_UNAWARE           = 0,
            PROCESS_SYSTEM_DPI_AWARE      = 1,
            PROCESS_PER_MONITOR_DPI_AWARE = 2
        }
#endregion
#region Windows Shell API Imports
        public const string DllName = "shcore.dll";
        [DllImportAttribute(DllName, CallingConvention = CallingConvention.Winapi)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        public static extern IntPtr SetProcessDpiAwareness(PROCESS_DPI_AWARENESS value);
#endregion
    }
}
