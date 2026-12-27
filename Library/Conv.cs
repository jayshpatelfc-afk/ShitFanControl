using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace OmenMon.Library {
    public static class Conv {
#region Data
        public const string RTF_CF1 = "\\cf1 ";
        public const string RTF_CF2 = "\\cf2 ";
        public const string RTF_CF3 = "\\cf3 ";
        public const string RTF_CF4 = "\\cf4 ";
        public const string RTF_CF5 = "\\cf5 ";
        public const string RTF_CF6 = "\\cf6 ";
        public const string RTF_LINE = "\\line ";
        public const string RTF_STRIKE0 = "\\strike0 ";
        public const string RTF_STRIKE1 = "\\strike ";
        public const string RTF_SUB1 = "\\sub ";
        public const string RTF_SUBSUP0 = "\\nosupersub ";
        public enum SpecialChar : uint {
            ArrowDown            = 0x2193,
            Asterisk6            = 0x1f7b7,
            Asterisk8            = 0x2733,
            Asterisk8Medium      = 0x1f7bc,
            AsteriskLow          = 0x204e,
            Bullet               = 0x2022,
            BulletOp             = 0x2219,
            Degree               = 0x00b0,
            DegreeCelsius        = 0x2103,
            DiamondEmpty         = 0x25c7,
            DiamondHalfBottom    = 0x2b19,
            DiamondHalfLeft      = 0x2b16,
            DiamondHalfRight     = 0x2b17,
            DiamondHalfTop       = 0x2b18,
            DiamondMedium        = 0x2b25,
            DiamondMediumEmpty   = 0x2b26,
            DiamondOp            = 0x22c4,
            Division             = 0x00f7,
            DotOp                = 0x22c5,
            FastForwardRight     = 0x23e9,
            FastForwardUp        = 0x23eb,
            FourVerticalDots     = 0x205e,
            GuillemotDoubleLeft  = 0x00ab,
            GuillemotDoubleRight = 0x00bb,
            GuillemotSingleLeft  = 0x2039,
            GuillemotSingleRight = 0x203a,
            HeavyCheckmark       = 0x2714,
            HeavyMultiplication  = 0x2716,
            LeftToRight          = 0x200E,
            Middot               = 0x00b7,
            Multiplication       = 0x00d7,
            Pause                = 0x23f8,
            PlayPause            = 0x23ef,
            PlusMinus            = 0x00b1,
            PowerOff             = 0x2b58,
            PowerOn              = 0x23fd,
            PowerOnOff           = 0x23fb,
            Prime1               = 0x2032,
            Prime2               = 0x2033,
            Record               = 0x23fa,
            RewindDown           = 0x23ec,
            RewindLeft           = 0x23ea,
            Ring                 = 0x2218,
            Saltire              = 0x1f7ab,
            SpaceEm              = 0x2003,
            SpaceEn              = 0x2002,
            SpacePerEm3          = 0x2004,
            SpacePerEm4          = 0x2005,
            SpacePerEm6          = 0x2006,
            Stop                 = 0x23f9,
            Sub0                 = 0x2080,
            Sub1                 = 0x2081,
            Sub2                 = 0x2082,
            Sub3                 = 0x2083,
            Sub4                 = 0x2084,
            Sub5                 = 0x2085,
            Sub6                 = 0x2086,
            Sub7                 = 0x2087,
            Sub8                 = 0x2088,
            Sub9                 = 0x2089,
            SubMinus             = 0x208b,
            SubPlus              = 0x208a,
            Sup0                 = 0x2070,
            Sup1                 = 0x00b9,
            Sup2                 = 0x00b2,
            Sup3                 = 0x00b3,
            Sup4                 = 0x2074,
            Sup5                 = 0x2075,
            Sup6                 = 0x2076,
            Sup7                 = 0x2077,
            Sup8                 = 0x2078,
            Sup9                 = 0x2079,
            SupMinus             = 0x207b,
            SupPlus              = 0x207a,
            TrackNext            = 0x23ed,
            TrackPrev            = 0x23ee,
            TriangleDown         = 0x23f7,
            TriangleNext         = 0x23f5,
            TrianglePrev         = 0x23f4,
            TriangleUp           = 0x23f6,
            Tricolon             = 0x205d
        }
#endregion
#region Conversion & Evaluation Methods
        public static bool ArraysEqual<T>(T[] a1, T[] a2) {
            if(ReferenceEquals(a1, a2))
                return true;
            if(a1 == null || a2 == null)
                return false;
            if(a1.Length != a2.Length)
                return false;
            EqualityComparer<T> c = EqualityComparer<T>.Default;
            for(int i = 0; i < a1.Length; i++)
                if(!c.Equals(a1[i], a2[i]))
                    return false;
            return true;
        }
        public static bool GetBit(byte b, int bit) {
           return ((b >> bit) & 1U) != 0;
        }
        public static byte GetBitCount(ulong value) {
            ulong result = value - ((value >> 1) & 0x5555555555555555UL);
            result = (result & 0x3333333333333333UL) + ((result >> 2) & 0x3333333333333333UL);
            return (byte)(unchecked(((result + (result >> 4)) & 0xF0F0F0F0F0F0F0FUL) * 0x101010101010101UL) >> 56);
        }
        public static bool GetBool(string arg, out bool value) {
            value = false;
            switch(arg.ToLower()) {
                case "1":
                case "on":
                case "true":
                case "yes":
                    value = true;
                    return true;
                case "0":
                case "off":
                case "false":
                case "no":
                    return true;
                default:
                    return false;
            }
        }
        public static byte GetByte(string arg) {
            byte value = 0;
            GetByte(arg, out value);
            return value;
        }
        public static bool GetByte(string arg, out byte value) {
            value = 0;
            try {
                if(arg.StartsWith("0x"))
                   value = Convert.ToByte(arg.Substring(2), 16);
                else if(arg.StartsWith("0b"))
                   value = Convert.ToByte(arg.Substring(2), 2);
                else
                   value = Convert.ToByte(arg, 10);
                return true;
            } catch {
                return false;
                }
        }
        public static byte[] GetByteArray(object data, int length = 0) {
            int bufferSize = Marshal.SizeOf(data);
            int copySize = length > 0 ? length < bufferSize ? length : bufferSize : bufferSize;
            byte[] result = new byte[copySize];
            IntPtr pointer = Marshal.AllocHGlobal(bufferSize);
            Marshal.StructureToPtr(data, pointer, true);
            Marshal.Copy(pointer, result, 0, copySize);
            Marshal.FreeHGlobal(pointer);
            return result;
        }
        public static byte[] GetByteArray(string text) {
            byte[] result = new byte[text.Length / 2];
            int i = -1;
            while(2 * ++i < text.Length)
                result[i] = (byte)
                    (GetNibble((byte) text[2 * i]) << 4
                    | GetNibble((byte) text[(2 * i) + 1]));
            return result;
            byte GetNibble(int value) {
                value -= 0x30;
                if((byte) value <= 9)
                    return (byte) value;
                value -= 0x11;
                if((byte) value <= 5)
                    return (byte) (value + 0x0A);
                value -= 0x20;
                if((byte) value <= 5)
                    return (byte) (value + 0x0A);
                return 0xFF;
            }
        }
        public static string GetChar(SpecialChar charId) {
            return System.Char.ConvertFromUtf32((int) charId);
        }
        public static string GetChar(int charId) {
            return System.Char.ConvertFromUtf32(charId);
        }
        public static uint GetColorComponent(int color, int part) {
            if(part == 0)
                return (uint) color & 0x000000FF;
            else if(part == 1)
                return ((uint) color & 0x0000FF00) >> 8;
            else if(part == 2)
                return ((uint) color & 0x00FF0000) >> 16;
            else
                return ((uint) color & 0xFF000000) >> 24;
        }
        public static int GetColorMaxAlpha(int color) {
            return color | unchecked((int) 0xFF000000);
        }
        public static int GetColorNoAlpha(int color) {
            return color & unchecked((int) 0x00FFFFFF);
        }
        public static int GetColorReverse(int color) {
            return (color & 0x00FF00) | ((color & 0xFF0000) >> 16) | ((color & 0x0000FF) << 16);
        }
        public static string GetColorString(int color) {
            return Conv.GetString((uint) Conv.GetColorNoAlpha(color), 6, 16);
        }
        public static string GetColorStringRtf(int color) {
            return "\\red" + GetString((uint) GetColorComponent(color, 2), 1, 10)
                + "\\green" + GetString((uint) GetColorComponent(color, 1), 1, 10)
                + "\\blue" + GetString((uint) GetColorComponent(color, 0), 1, 10) + ";";
        }
        public static int GetConstrained(int value, int min, int max) {
            return value > min ?
                value < max ?
                   value : max : min;
        }
        public static string GetString(byte[] value) {
            return BitConverter.ToString(value).Replace("-", "").ToLower();
        }
        public static string GetString(uint value, int padding = 2, int nbase = 16) {
            return Convert.ToString(value, nbase).PadLeft(padding, '0');
        }
        public static string GetUnicodeStringRtf(string text) {
            string output = "";
            foreach(char c in text)
                if(c <= 0x7F)
                    output += c;
                else
                    output += "\\u" + Convert.ToUInt32(c) + "?";
            return output;
        }
        public static bool GetWord(string arg, out ushort value) {
            value = 0;
            try {
                if(arg.StartsWith("0x"))
                   value = Convert.ToUInt16(arg.Substring(2), 16);
                else if(arg.StartsWith("0b"))
                   value = Convert.ToUInt16(arg.Substring(2), 2);
                else
                   value = Convert.ToUInt16(arg, 10);
                return true;
            } catch {
                return false;
                }
        }
#endregion
    }
}
