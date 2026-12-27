using System;
using System.Runtime.InteropServices;
namespace OmenMon.External {
    public class ColorMgmt {
#region Microsoft Color Matching System DLL Imports
        public const string DllName = "mscms.dll";
        [DllImport(DllName, CallingConvention = CallingConvention.Winapi)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        public static extern bool WcsSetCalibrationManagementState(bool bIsEnabled);
#endregion
    }
}
