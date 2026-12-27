using System;
using System.Runtime.InteropServices;
namespace OmenMon.External {
    public class Gdi32 {
#region Windows Graphics Device Interface API Data
        public enum DeviceCap {
            DRIVERVERSION   =   0,
            TECHNOLOGY      =   2,
            HORZSIZE        =   4,
            VERTSIZE        =   6,
            HORZRES         =   8,
            VERTRES         =  10,
            BITSPIXEL       =  12,
            PLANES          =  14,
            NUMBRUSHES      =  16,
            NUMPENS         =  18,
            NUMMARKERS      =  20,
            NUMFONTS        =  22,
            NUMCOLORS       =  24,
            PDEVICESIZE     =  26,
            CURVECAPS       =  28,
            LINECAPS        =  30,
            POLYGONALCAPS   =  32,
            TEXTCAPS        =  34,
            CLIPCAPS        =  36,
            RASTERCAPS      =  38,
            ASPECTX         =  40,
            ASPECTY         =  42,
            ASPECTXY        =  44,
            SHADEBLENDCAPS  =  45,
            LOGPIXELSX      =  88,
            LOGPIXELSY      =  90,
            SIZEPALETTE     = 104,
            NUMRESERVED     = 106,
            COLORRES        = 108,
            PHYSICALWIDTH   = 110,
            PHYSICALHEIGHT  = 111,
            PHYSICALOFFSETX = 112,
            PHYSICALOFFSETY = 113,
            SCALINGFACTORX  = 114,
            SCALINGFACTORY  = 115,
            VREFRESH        = 116,
            DESKTOPVERTRES  = 117,
            DESKTOPHORZRES  = 118,
            BLTALIGNMENT    = 119
        }
        public const int HWND_BROADCAST = 0xFFFF;
        public const int SW_SHOWNORMAL = 0x01;
        public const int SW_RESTORE    = 0x09;
        public const int VK_ENTER = 0x0D;
        public const int WM_CHAR = 0x0102;
#endregion
#region Windows Graphics Device Interface API Imports
        public const string DllName = "gdi32.dll";
        [DllImport(DllName, CallingConvention = CallingConvention.Winapi)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        public static extern IntPtr AddFontMemResourceEx(IntPtr pFileView, uint cjSize, IntPtr pvReserved, [In] ref uint pNumFonts);
        [DllImport(DllName, CallingConvention = CallingConvention.Winapi)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        public static extern int GetDeviceCaps(IntPtr hdc, DeviceCap nIndex);
        [DllImport(DllName, CallingConvention = CallingConvention.Winapi)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        public static extern int GetPixel(IntPtr hDC, int x, int y);
        [DllImport(DllName, CallingConvention = CallingConvention.Winapi)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        public static extern bool RemoveFontMemResourceEx(IntPtr h);
#endregion
    }
}
