using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using OmenMon.External;
namespace OmenMon.Library {
    public static class Os {
#region Console
        public static bool IsConsolePowerShell() {
            uint[] list = new uint[1];
            uint count = Kernel32.GetConsoleProcessList(list, 1);
            if(count <= 0)
                return false;
            list = new uint[count];
            count = Kernel32.GetConsoleProcessList(list, count);
            for(int i = 0; i < list.Length; i++)
                if(Process.GetProcessById((int) list[i]).ProcessName.ToLower().Contains("cmd"))
                    return false;
            return true;
        }
#endregion
#region Display Control
        public static int GetRefreshRate() {
            User32.DEVMODE d = new User32.DEVMODE();
            d.dmDeviceName = new string(new char[32]);
            d.dmFormName = new string(new char[32]);
            d.dmSize = (short) Marshal.SizeOf(d);
            User32.EnumDisplaySettings(null, User32.ENUM_CURRENT_SETTINGS, ref d);
            return d.dmDisplayFrequency;
        }
        public static void ReloadColorSettings() {
            ColorMgmt.WcsSetCalibrationManagementState(false);
            ColorMgmt.WcsSetCalibrationManagementState(true);
        }
        public static void SetDisplayOff() {
            User32.SendMessage(
                (IntPtr) User32.HWND_BROADCAST,
                User32.WM_SYSCOMMAND,
                (IntPtr) User32.SC_MONITORPOWER,
                (IntPtr) User32.MONITORPOWER.STANDBY);
        }
        public static void SetRefreshRate(int frequency) {
            User32.DEVMODE d = new User32.DEVMODE();
            d.dmDeviceName = new string(new char[32]);
            d.dmFormName = new string(new char[32]);
            d.dmSize = (short) Marshal.SizeOf(d);
            User32.EnumDisplaySettings(null, User32.ENUM_CURRENT_SETTINGS, ref d);
            d.dmDisplayFrequency = frequency;
            if(User32.ChangeDisplaySettings(ref d, User32.CDS_TEST) != User32.DISP_CHANGE_FAILED)
                User32.ChangeDisplaySettings(ref d, User32.CDS_UPDATEREGISTRY);
        }
#endregion
#region Restart & Reload
        public static void EnableTokenPrivilege(string value) {
            IntPtr handle = IntPtr.Zero;
            AdvApi32.OpenProcessToken(Process.GetCurrentProcess().Handle, AdvApi32.TOKEN_ADJUST_PRIVILEGES | AdvApi32.TOKEN_QUERY, ref handle);
            AdvApi32.LUID luid = new AdvApi32.LUID();
            AdvApi32.LookupPrivilegeValue("", value, ref luid);
            AdvApi32.TOKEN_PRIVILEGES privileges;
            privileges.PrivilegeCount = 1;
            privileges.Privileges.Attributes = AdvApi32.SE_PRIVILEGE_ENABLED;
            privileges.Privileges.Luid = luid;
            AdvApi32.TOKEN_PRIVILEGES privilegesOut = new AdvApi32.TOKEN_PRIVILEGES();
            int size = 4;
            AdvApi32.AdjustTokenPrivileges(handle, 0, ref privileges, 4 + (12 * privileges.PrivilegeCount), ref privilegesOut, ref size);
        }
        public static void RemoveOnReboot(string name) {
            Kernel32.MoveFileEx(name, null, Kernel32.MoveFileFlags.MOVEFILE_DELAY_UNTIL_REBOOT);
        }
        public static void RestartService(string name) {
            IntPtr manager, service;
            if((manager = AdvApi32.OpenSCManager(null, null, AdvApi32.SC_MANAGER_ACCESS_MASK.SC_MANAGER_ALL_ACCESS)) == IntPtr.Zero)
                return;
            if((service = AdvApi32.OpenService(manager, name, AdvApi32.SERVICE_ACCESS_MASK.SERVICE_ALL_ACCESS)) == IntPtr.Zero) {
                AdvApi32.CloseServiceHandle(manager);
                return;
            }
            AdvApi32.SERVICE_STATUS status = new();
            AdvApi32.ControlService(service, AdvApi32.SERVICE_CONTROL.SERVICE_CONTROL_STOP, ref status);
            while(status.dwCurrentState != (uint) AdvApi32.SERVICE_STATE.SERVICE_STOPPED) {
                AdvApi32.QueryServiceStatus(service, ref status);
                Thread.Sleep(Config.WaitToStopService);
            }
            AdvApi32.StartService(service, 0, null);
            AdvApi32.CloseServiceHandle(service);
            AdvApi32.CloseServiceHandle(manager);
        }
        public const int WM_SHELL_RESTART = User32.WM_USER + 0x01B4;
        public const string WC_SHELL = "Shell_TrayWnd";
        public static void RestartShell() {
            IntPtr handle = User32.FindWindow(WC_SHELL, null);
            User32.PostMessage(handle, WM_SHELL_RESTART, (IntPtr) 0, (IntPtr) 0);
            do {
                if((handle = User32.FindWindow(WC_SHELL, null)) == (IntPtr) 0)
                    break;
                Thread.Sleep(Config.WaitToStopProcess);
            } while(true);
            using(RegistryKey key = Registry.LocalMachine.OpenSubKey(Config.RegShellKey, true)) {
                Process shell = new Process();
                shell.StartInfo.FileName =
                    Environment.GetEnvironmentVariable(Config.EnvVarSysRoot)
                    + "\\" + (string) key.GetValue(Config.RegShellValue);
                shell.StartInfo.UseShellExecute = true;
                shell.Start();
            }
        }
        public static int RestartSystem(bool force = false) {
            EnableTokenPrivilege("SeShutdownPrivilege");
            return User32.ExitWindowsEx(
                force ? User32.EWX_FORCE | User32.EWX_REBOOT : User32.EWX_REBOOT,
                User32.SHTDN_REASON_MAJOR_HARDWARE
                | User32.SHTDN_REASON_MINOR_RECONFIG
                | User32.SHTDN_REASON_FLAG_PLANNED);
        }
#endregion
#region Task Scheduling
        public static void AddTask(string folderName, string taskName, string command = "", string args = "", bool logonTrigger = false) {
            TaskSchd.ITaskService service = (TaskSchd.ITaskService) new TaskSchd.TaskSchedulerClass();
            service.Connect();
            TaskSchd.ITaskDefinition definition = service.NewTask(0);
            definition.Principal.LogonType = TaskSchd.LogonType.InteractiveToken;
            definition.Principal.RunLevel = TaskSchd.RunLevel.Highest;
            definition.RegistrationInfo.Author = null;
            definition.Settings.AllowDemandStart = true;
            definition.Settings.AllowHardTerminate = true;
            definition.Settings.Compatibility = TaskSchd.Compatibility.V2;
            definition.Settings.DisallowStartIfOnBatteries = false;
            definition.Settings.Enabled = true;
            definition.Settings.ExecutionTimeLimit = "PT0S";
            definition.Settings.Hidden = false;
            definition.Settings.IdleSettings.IdleDuration = "";
            definition.Settings.IdleSettings.StopOnIdleEnd = false;
            definition.Settings.IdleSettings.RestartOnIdle = false;
            definition.Settings.IdleSettings.WaitTimeout = "";
            definition.Settings.MultipleInstances = TaskSchd.InstancesPolicy.IgnoreNew;
            definition.Settings.Priority = TaskSchd.Priority.Normal;
            definition.Settings.RestartCount = 0;
            definition.Settings.RunOnlyIfIdle = false;
            definition.Settings.RunOnlyIfNetworkAvailable = false;
            definition.Settings.StartWhenAvailable = true;
            definition.Settings.StopIfGoingOnBatteries = false;
            definition.Settings.WakeToRun = false;
            TaskSchd.IAction action = definition.Actions.Create(TaskSchd.ActionType.Execute);
            ((TaskSchd.IExecAction) action).Path = command == "" ? Config.AppFile : command;
            if(args != "")
                ((TaskSchd.IExecAction) action).Arguments = args;
            TaskSchd.ITrigger trigger = null;
            if(logonTrigger) {
                trigger = definition.Triggers.Create(TaskSchd.TriggerType.Logon);
                trigger.Enabled = true;
            }
            TaskSchd.ITaskFolder folder = service.GetFolder(folderName);
            try {
                folder.RegisterTaskDefinition(
                    taskName,
                    definition,
                    TaskSchd.Registration.CreateOrUpdate,
                    null,
                    null,
                    TaskSchd.LogonType.None,
                    null);
            } finally {
                if(logonTrigger)
                    Marshal.ReleaseComObject(trigger);
                Marshal.ReleaseComObject(action);
                Marshal.ReleaseComObject(definition);
                Marshal.ReleaseComObject(folder);
                Marshal.ReleaseComObject(service);
            }
        }
        public static void DeleteTask(string folderName, string taskName) {
            TaskSchd.ITaskService service = (TaskSchd.ITaskService) new TaskSchd.TaskSchedulerClass();
            service.Connect();
            TaskSchd.ITaskFolder folder = service.GetFolder(folderName);
            try {
                folder.DeleteTask(taskName, 0);
            } finally {
                Marshal.ReleaseComObject(folder);
                Marshal.ReleaseComObject(service);
            }
        }
        public static bool HasTask(string folderName, string taskName) {
            TaskSchd.ITaskService service = (TaskSchd.ITaskService) new TaskSchd.TaskSchedulerClass();
            service.Connect();
            TaskSchd.ITaskFolder folder = service.GetFolder(folderName);
            try {
                folder.GetTask(taskName);
                return true;
            } catch {
                return false;
            } finally {
                Marshal.ReleaseComObject(folder);
                Marshal.ReleaseComObject(service);
            }
        }
#endregion
#region Window Manipulation
        public static int GetPixel(IntPtr hWnd, Point point) {
            IntPtr hDC = User32.GetDC(hWnd);
            int color = Gdi32.GetPixel(hDC, point.X, point.Y);
            User32.ReleaseDC(hWnd, hDC);
            return color;
        }
        public static string GetWindowText(IntPtr handle) {
            int length = User32.GetWindowTextLength(handle);
            char[] buffer = new char[length + 2];
            User32.GetWindowText(handle, buffer, buffer.Length);
            return new string(buffer);
        }
        public const int NOTIFY_ICON_TEXT_MAXLEN = 128;
        public static void SetNotifyIconText(NotifyIcon icon, string text) {
            if(text.Length >= NOTIFY_ICON_TEXT_MAXLEN)
                throw new ArgumentOutOfRangeException();
            BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            Type type = typeof(NotifyIcon);
            type.GetField("text", flags).SetValue(icon, text);
            if((bool) type.GetField("added", flags).GetValue(icon))
                type.GetMethod("UpdateIcon", flags)
                    .Invoke(icon, new object[] { true });
        }
#endregion
    }
}
