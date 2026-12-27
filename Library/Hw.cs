using System;
using System.Threading;
using System.Collections.Generic;
using Microsoft.Win32;
using OmenMon.Hardware.Ec;
using OmenMon.Hardware.Bios;
namespace OmenMon.Library {
    public static class Hw {
#region Initialization & Termination
        public static bool IsInitialized { get; private set; }
        public static void Initialize() {
            if(!IsInitialized) {
                IsInitialized = true;
            }
        }
        public static void Close() {
                if(Bios != null)
                try {
                    Bios.Close();
                } catch { }
                if(Ec != null)
                try {
                    Ec.Close();
                } catch { }
        }
#endregion
#region BIOS
        public static IBiosCtl Bios;
        public static void BiosInit() {
            Bios = BiosInterface();
            if(Bios == null || !Bios.IsInitialized)
                App.Exit(Config.ExitStatus.ErrorBios);
        }
        public static IBiosCtl BiosInterface() {
            var bios = BiosCtl.Instance;
            if(bios == null) {
                App.Error("ErrBiosNull");
                return null;
            }
            bios.Initialize();
            if(bios.IsInitialized) {
                return bios;
            } else {
                App.Error("ErrBiosInit");
                bios.Close();
            }
            return null;
        }
        public static void BiosExec(Action<IBiosCtl> callback, IBiosCtl bios) {
            callback(bios);
        }
        public static TResult BiosExec<TResult>(Func<IBiosCtl,TResult> callback, IBiosCtl bios) {
            return (TResult) callback(bios);
        }
        public static void BiosExec(Action<IBiosCtl> callback) {
            using(Bios = BiosInterface()) {
                if(Bios != null && Bios.IsInitialized) {
                    BiosExec(callback, Bios);
                }
            }
        }
        public static TResult BiosExec<TResult>(Func<IBiosCtl,TResult> callback) {
            using(Bios = BiosInterface()) {
                if(Bios != null && Bios.IsInitialized) {
                    return (TResult) BiosExec(callback, Bios);
                } else {
                    return default(TResult);
                }
            }
        }
        public static TResult BiosGet<TResult>(Func<TResult> biosMethod) {
            return Hw.BiosExec<TResult>(bios => {
                return (TResult) (object) biosMethod();
            }, Hw.Bios);
        }
        public static TResult BiosGetStruct<TResult>(Func<TResult> biosMethod) where TResult : struct {
            return Hw.BiosExec<TResult>(bios => {
                return (TResult) biosMethod();
            }, Hw.Bios);
        }
        public static void BiosSet(Action<bool> biosMethod, bool flag) {
            Hw.BiosExec(bios => {
                biosMethod(flag);
            }, Hw.Bios);
        }
        public static void BiosSet<T>(Action<T> biosMethod, T param) {
            Hw.BiosExec(bios => {
                biosMethod((T) param);
            }, Hw.Bios);
        }
        public static void BiosSetStruct(Action<BiosData.AnimTable> biosMethod, BiosData.AnimTable animTable) {
            Hw.BiosExec(bios => {
                biosMethod(animTable);
            }, Hw.Bios);
        }
        public static void BiosSetStruct(Action<BiosData.ColorTable> biosMethod, BiosData.ColorTable colorTable) {
            Hw.BiosExec(bios => {
                biosMethod(colorTable);
            }, Hw.Bios);
        }
        public static void BiosSetStruct(Action<BiosData.FanTable> biosMethod, BiosData.FanTable fanTable) {
            Hw.BiosExec(bios => {
                biosMethod(fanTable);
            }, Hw.Bios);
        }
        public static void BiosSetStruct(Action<BiosData.GpuPowerData> biosMethod, BiosData.GpuPowerData gpuPowerData) {
            Hw.BiosExec(bios => {
                biosMethod(gpuPowerData);
                Thread.Sleep(Config.GpuPowerSetInterval);
                biosMethod(gpuPowerData);
            }, Hw.Bios);
        }
#endregion
#region Embedded Controller
        public static IEmbeddedController Ec;
        public static void EcInit() {
            Ec = EcInterface();
            if(Ec == null || !Ec.IsInitialized)
                App.Exit(Config.ExitStatus.ErrorEc);
            }
        public static IEmbeddedController EcInterface() {
            var ec = EmbeddedController.Instance;
            if(ec == null) {
                App.Error("ErrEcNull");
                return null;
            }
            ec.Initialize();
            if(ec.IsInitialized) {
                return ec;
            } else {
                App.Error("ErrEcInit");
                ec.Close();
            }
            return null;
        }
        public static void EcExec(Action<IEmbeddedController> callback, IEmbeddedController ec) {
            if(ec.Request(Config.EcMutexTimeout)) {
                try {
                    callback(ec);
                } finally {
                    ec.Release();
                }
            }
            else {
                App.Error("ErrEcLock");
            }
        }
        public static TResult EcExec<TResult>(Func<IEmbeddedController,TResult> callback, IEmbeddedController ec) {
            if(ec.Request(Config.EcMutexTimeout)) {
                try {
                    return (TResult) callback(ec);
                } finally {
                    ec.Release();
                }
            } else {
                App.Error("ErrEcLock");
                return default(TResult);
            }
        }
        public static void EcExec(Action<IEmbeddedController> callback) {
            using(Ec = EcInterface()) {
                if(Ec != null) {
                    EcExec(callback, Ec);
                }
            }
        }
        public static TResult EcExec<TResult>(Func<IEmbeddedController,TResult> callback) {
            using(Ec = EcInterface()) {
                if(Ec != null) {
                    return (TResult) EcExec(callback, Ec);
                } else {
                    return default(TResult);
                }
            }
        }
        public static byte EcGetByte(byte register) {
            return Hw.EcExec<byte>(ec => {
                return ec.ReadByte(register);
            }, Hw.Ec);
        }
        public static ushort EcGetWord(byte register) {
            return Hw.EcExec<ushort>(ec => {
                return ec.ReadWord(register);
            }, Hw.Ec);
        }
        public static TResult EcGet<TResult>(byte register) {
            return (TResult) (object) EcGetByte(register);
        }
        public static void EcSetByte(byte register, byte value) {
            Hw.EcExec(ec => {
                ec.WriteByte(register, value);
            }, Hw.Ec);
        }
        public static void EcSetWord(byte register, ushort value) {
            Hw.EcExec(ec => {
                ec.WriteWord(register, value);
            }, Hw.Ec);
        }
        public static void EcSet(byte register, byte value) {
            EcSetByte(register, value);
        }
        public static void EcSet(byte register, ushort value) {
            EcSetWord(register, value);
        }
#endregion
#region Graphics
        public enum NvMuxState : int {
            Optimus  = 0x00000001,
            Discrete = 0x00000002
        }
        public static NvMuxState NvMuxGetState() {
            using(RegistryKey key = Registry.LocalMachine.OpenSubKey(Config.RegMuxKey, true))
                return (NvMuxState) (int) key.GetValue(Config.RegMuxValue);
        }
#endregion
#region Tasks
        public static bool TaskGet(Config.TaskId task) {
            return Os.HasTask(Config.TaskFolder, Config.Task[task][0]);
        }
        public static void TaskSet(Config.TaskId task, bool flag) {
            using WmiEvent wmiEvent = new WmiEvent();
            string taskName = Enum.GetName(typeof(Config.TaskId), task);
            try {
                Os.DeleteTask(Config.TaskFolder, Config.Task[task][0]);
            } catch { }
            if(task != Config.TaskId.Gui) {
                    wmiEvent.DeleteBinding(Config.AppName + taskName + Config.WmiEventSuffixFilter, WmiEvent.BindingLookup.ByFilter);
                    wmiEvent.DeleteConsumer(Config.AppName + taskName + Config.WmiEventSuffixConsumer);
                    wmiEvent.DeleteFilter(Config.AppName + taskName + Config.WmiEventSuffixFilter);
                }
            if(flag) {
                try {
                    Os.AddTask(
                        Config.TaskFolder, Config.Task[task][0], "",
                        Config.Task[task][1], task == Config.TaskId.Gui ? true : false);
                } catch { }
                if(task != Config.TaskId.Gui) {
                    wmiEvent.CreateBinding(
                        wmiEvent.CreateConsumer(new Dictionary<string, object>() {
                            ["CommandLineTemplate"] = Config.TaskRunPath + " "
                                + Config.TaskRunArgs + "\"" + Config.AppName + " " + taskName + "\"",
                            ["ExecutablePath"] = Config.TaskRunPath,
                            ["Name"] = Config.AppName + taskName + Config.WmiEventSuffixConsumer }),
                        wmiEvent.CreateFilter(new Dictionary<string, object>() {
                                ["EventNameSpace"] = Config.Task[task][2],
                                ["Query"] = Config.Task[task][3].Replace("\\", "\\\\"),
                                ["QueryLanguage"] = Config.WmiQueryLang,
                                ["Name"] = Config.AppName + taskName + Config.WmiEventSuffixFilter }));
                }
            }
        }
#endregion
    }
}
