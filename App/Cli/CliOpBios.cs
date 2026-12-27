using System;
using OmenMon.Hardware.Bios;
using OmenMon.Library;
namespace OmenMon.AppCli {
    public static partial class CliOp {
#region BIOS Information Retrieval
        private static void BiosGet(string message, Func<bool> biosMethod) {
            bool value = (bool) (object) Hw.BiosGet<bool>(biosMethod);
            Cli.PrintBiosResult(false, message, value);
        }
        private static void BiosGet(string message, Func<string> biosMethod, string extra = null) {
            string value = (string) (object) Hw.BiosGet<string>(biosMethod);
            Cli.PrintBiosResult(false, message, value, extra);
        }
        private static void BiosGet<TResult>(string message, Func<TResult> biosMethod, string extra = null) {
            byte value = (byte) (object) Hw.BiosGet<TResult>(biosMethod);
            Cli.PrintBiosResult(false, message, value, typeof(TResult).IsEnum ? Enum.GetName(typeof(TResult), value) : extra);
        }
        private static void BiosGetFanLevel<TFanType>(string message, Func<byte[]> biosMethod) {
            byte[] data = Hw.BiosGet(biosMethod);
            Cli.PrintBiosResult(false, String.Format(message, 1), data[0], Enum.GetName(typeof(TFanType), 1));
            Cli.PrintBiosResult(false, String.Format(message, 2), data[1], Enum.GetName(typeof(TFanType), 2));
        }
        private static void BiosGetFanType(string messageCommon, string messageEach, Func<byte> biosMethod) {
            byte value = Hw.BiosGet(biosMethod);
            Cli.PrintBiosResult(false, messageCommon, value, Config.Locale.Get(Config.L_CLI + "DetailsFollow"));
            Cli.PrintBiosResult(false, String.Format(messageEach, 1), (byte) (value & 0x0F), Enum.GetName(typeof(BiosData.FanType), value & 0x0F));
            Cli.PrintBiosResult(false, String.Format(messageEach, 2), (byte) (value >> 4), Enum.GetName(typeof(BiosData.FanType), value >> 4));
        }
        private static void BiosGetStruct<TResult>(string message, Func<TResult> biosMethod, string extra = null) where TResult : struct {
            dynamic data = Hw.BiosGetStruct<TResult>(biosMethod);
            Cli.PrintBiosResult(false, message, data);
        }
#endregion
#region BIOS Assignment Operations
        private static void BiosSet(string message, string param, Action<bool> biosMethod) {
            bool value;
            if(!Conv.GetBool(param, out value))
                App.Error("ErrNeedValueBool|DataSyntaxBool");
            else {
                Cli.PrintBiosResult(true, message, value);
                Hw.BiosSet(biosMethod, value);
            }
        }
        private static void BiosSet<T>(string message, string param, Action<T> biosMethod, string extra) {
            bool valueSet = false;
            byte value = 0xFF;
            if(typeof(T).IsEnum) try {
                value = (byte) (object) (T) Enum.Parse(typeof(T), param);
                valueSet = true;
            } catch { }
            if(!valueSet && !Conv.GetByte(param, out value))
                App.Error(typeof(T).IsEnum ? extra : "ErrNeedValueByte|DataSyntaxByte");
            else {
                Cli.PrintBiosResult(true, message, value, typeof(T).IsEnum ? Enum.GetName(typeof(T), value) : extra);
                Hw.BiosSet<T>(biosMethod, (T) (object) value);
            }
        }
        private static void BiosSetFanLevel<TFanType>(string message, string param, Action<byte[]> biosMethod) {
            try {
                string[] level = param.Split(',');
                byte[] levelValue = new byte[2];
                Conv.GetByte(level[0], out levelValue[0]);
                Conv.GetByte(level[1], out levelValue[1]);
                Cli.PrintBiosResult(true, String.Format(message, 1), levelValue[0], Enum.GetName(typeof(TFanType), 1));
                Cli.PrintBiosResult(true, String.Format(message, 2), levelValue[1], Enum.GetName(typeof(TFanType), 2));
                Hw.BiosSet(biosMethod, levelValue);
            } catch {
                App.Error("ErrNeedValueFanLevel|DataSyntaxFanLevel");
            }
        }
        private static void BiosSetStruct(string message, string param, Action<BiosData.AnimTable> biosMethod) {
            try {
                byte[] result = Conv.GetByteArray(param);
                if(result.Length > 128) throw new ArgumentOutOfRangeException();
                BiosData.AnimTable AnimTable = new BiosData.AnimTable(result);
                Cli.PrintBiosResult(true, message, AnimTable);
                Hw.BiosSetStruct(biosMethod, AnimTable);
            } catch {
                App.Error("ErrNeedValueByteArray|DataSyntaxByteArray");
            }
        }
        private static void BiosSetStruct(string message, string param, Action<BiosData.ColorTable> biosMethod) {
            BiosData.ColorTable colorTable;
            try {
                if(Config.ColorPreset.ContainsKey(param))
                    colorTable = Config.ColorPreset[param];
                else if(param.Contains(" ") && Config.ColorPreset.ContainsKey(param.Replace('_', ' ')))
                    colorTable = Config.ColorPreset[param.Replace('_', ' ')];
                else
                    colorTable = new BiosData.ColorTable(param);
                Cli.PrintBiosResult(true, message, colorTable);
                Hw.BiosSetStruct(biosMethod, colorTable);
            } catch {
                App.Error("ErrNeedValueColor4|DataSyntaxColor4");
            }
        }
        private static void BiosSetStruct(string message, string param, Action<BiosData.FanTable> biosMethod) {
            BiosData.FanTable fanTable = new BiosData.FanTable();
            int level = 0;
            try {
                foreach(string levelEntry in param.Split(':')) {
                    string[] levelArray = levelEntry.Split(',');
                    byte[] levelValues = new byte[3];
                    Conv.GetByte(levelArray[0], out levelValues[0]);
                    Conv.GetByte(levelArray[1], out levelValues[1]);
                    Conv.GetByte(levelArray[2], out levelValues[2]);
                    fanTable.Level[level] = new BiosData.FanLevel(levelValues);
                    level++;
                }
                fanTable.LevelCount = (byte) level;
                Cli.PrintBiosResult(true, message, fanTable);
                if(level > 14) throw new ArgumentOutOfRangeException();
                Hw.BiosSetStruct(biosMethod, fanTable);
            } catch {
                App.Error("ErrNeedValueFanTable|DataSyntaxFanTable");
            }
        }
        private static void BiosSetStruct(string message, string param, Action<BiosData.GpuPowerData> biosMethod) {
            bool valueSet = false;
            BiosData.GpuPowerData value = new BiosData.GpuPowerData();
            switch(param.ToLower()) {
                case "max":
                case "maximum":
                    value = new BiosData.GpuPowerData(BiosData.GpuPowerLevel.Maximum);
                    valueSet = true;
                    break;
                case "med":
                case "medium":
                case "mid":
                case "middle":
                    value = new BiosData.GpuPowerData(BiosData.GpuPowerLevel.Medium);
                    valueSet = true;
                    break;
                case "default":
                case "min":
                case "minimum":
                    value = new BiosData.GpuPowerData(BiosData.GpuPowerLevel.Minimum);
                    valueSet = true;
                    break;
                default:
                    App.Error("ErrNeedValueGpuPowerLevel|DataSyntaxGpuPowerLevel");
                    break;
            }
            if(valueSet) {
                Cli.PrintBiosResult(true, message, value);
                Hw.BiosSetStruct(biosMethod, value);
                }
        }
#endregion
    }
}
