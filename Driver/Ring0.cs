using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using OmenMon.External;
namespace OmenMon.Driver {
    public static class Ring0 {
        private static Driver driver;
        private static string driverFilePath;
        private static readonly StringBuilder log = new();
        public static bool IsOpen => driver != null;
#region Driver Setup Methods
        public static void Close() {
            if(driver != null) {
                uint refCount = 0;
                driver.DeviceIOControl(Kernel32.IOCTL_OLS_GET_REFCOUNT, null, ref refCount);
                driver.Close();
                if(refCount <= 1)
                    driver.Delete();
                driver = null;
            }
            Delete();
        }
        private static void Delete() {
            try {
                if(driverFilePath != null && File.Exists(driverFilePath))
                    File.Delete(driverFilePath);
                driverFilePath = null;
            } catch {
            }
        }
        private static bool Extract(string filePath) {
            Assembly assembly = typeof(Ring0).Assembly;
            long requiredLength = 0;
            try {
                using Stream stream = assembly.GetManifestResourceStream("OmenMon.Driver.sys.gz");
                if(stream != null) {
                    using FileStream target = new(filePath, FileMode.Create);
                    stream.Position = 1;
                    using var gzipStream = new GZipStream(stream, CompressionMode.Decompress);
                    gzipStream.CopyTo(target);
                    requiredLength = target.Length;
                }
            } catch {
                return false;
            }
            if(HasValidFile())
                return true;
            var stopwatch = new Stopwatch();
            stopwatch.Start();
            while (stopwatch.ElapsedMilliseconds < 2000) {
                if(HasValidFile())
                    return true;
                Thread.Yield();
            }
            return false;
            bool HasValidFile() {
                try {
                    return File.Exists(filePath) && new FileInfo(filePath).Length == requiredLength;
                } catch {
                    return false;
                }
            }
        }
        public static void Open() {
            log.Length = 0;
            if(driver != null)
                return;
            driver = new Driver(GetServiceName(), "WinRing0_1_2_0");
            driver.Open();
            if(!driver.IsOpen) {
                driverFilePath = GetFilePath();
                if(driverFilePath != null && Extract(driverFilePath)) {
                    if(driver.Install(driverFilePath, out string firstError)) {
                        driver.Open();
                        if(!driver.IsOpen)
                            log.AppendLine("Failed to open driver after installation");
                    } else {
                        driver.Delete();
                        Thread.Sleep(2000);
                        if(driver.Install(driverFilePath, out string secondError)) {
                            driver.Open();
                            if(!driver.IsOpen)
                                log.AppendLine("Failed to open driver after re-installation");
                        } else {
                            log.Append($"Failed to install driver from file: \"{driverFilePath}\"").AppendLine(File.Exists(driverFilePath) ? " (exists) " : " (non-existent) ");
                            log.Append("1st Try: ").AppendLine(firstError + " ");
                            log.Append("2nd Try: ").AppendLine(secondError + " ");
                        }
                    }
                    if(!driver.IsOpen) {
                        driver.Delete();
                        Delete();
                    }
                } else {
                    log.AppendLine("Failed to extract driver");
                }
            }
            if(!driver.IsOpen)
                driver = null;
        }
#endregion
#region Helper Methods
        private static string GetFilePath() {
            string filePath = null;
            try {
                ProcessModule processModule = Process.GetCurrentProcess().MainModule;
                if(!string.IsNullOrEmpty(processModule?.FileName)) {
                    filePath = Path.ChangeExtension(processModule.FileName, ".sys");
                    if(CanCreate(filePath))
                        return filePath;
                }
            } catch {
            }
            string previousFilePath = filePath;
            filePath = GetPathFromAssembly(Assembly.GetExecutingAssembly());
            if(previousFilePath != filePath && !string.IsNullOrEmpty(filePath) && CanCreate(filePath))
                return filePath;
            previousFilePath = filePath;
            filePath = GetPathFromAssembly(typeof(Ring0).Assembly);
            if(previousFilePath != filePath && !string.IsNullOrEmpty(filePath) && CanCreate(filePath))
                return filePath;
            try {
                filePath = Path.GetTempFileName();
                if(!string.IsNullOrEmpty(filePath)) {
                    filePath = Path.ChangeExtension(filePath, ".sys");
                    if(CanCreate(filePath))
                        return filePath;
                }
            } catch {
                return null;
            }
            return null;
            static string GetPathFromAssembly(Assembly assembly) {
                try {
                    string location = assembly?.Location;
                    return !string.IsNullOrEmpty(location) ? Path.ChangeExtension(location, ".sys") : null;
                } catch {
                    return null;
                }
            }
            static bool CanCreate(string path) {
                try {
                    using (File.Create(path, 1, FileOptions.DeleteOnClose))
                        return true;
                } catch {
                    return false;
                }
            }
        }
        private static string GetServiceName() {
            string name;
            try {
                ProcessModule processModule = Process.GetCurrentProcess().MainModule;
                if(!string.IsNullOrEmpty(processModule?.FileName)) {
                    name = Path.GetFileNameWithoutExtension(processModule.FileName);
                    if(!string.IsNullOrEmpty(name))
                        return GetName(name);
                }
            } catch {
            }
            name = GetNameFromAssembly(Assembly.GetExecutingAssembly());
            if(!string.IsNullOrEmpty(name))
                return GetName(name);
            name = GetNameFromAssembly(typeof(Ring0).Assembly);
            if(!string.IsNullOrEmpty(name))
                return GetName(name);
            name = nameof(OmenMon);
            return GetName(name);
            static string GetNameFromAssembly(Assembly assembly) {
                return assembly?.GetName().Name;
            }
            static string GetName(string name) {
                return $"R0{name}".Replace(" ", string.Empty).Replace(".", "_");
            }
        }
        public static string GetStatus() {
            return log.ToString();
        }
#endregion
#region Input/Output (I/O) Port Operations
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct WriteIoPortInput {
            public uint PortNumber;
            public byte Value;
        }
        public static byte ReadIoPort(uint port) {
            if(driver == null)
                return 0;
            uint value = 0;
            driver.DeviceIOControl(Kernel32.IOCTL_OLS_READ_IO_PORT_BYTE, port, ref value);
            return (byte) (value & 0xFF);
        }
        public static void WriteIoPort(uint port, byte value) {
            if(driver == null)
                return;
            WriteIoPortInput input = new() {
                PortNumber = port,
                Value = value };
            driver.DeviceIOControl(Kernel32.IOCTL_OLS_WRITE_IO_PORT_BYTE, input);
        }
#endregion
#region Model-Specific Register (MSR) Operations
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct WriteMsrInput {
            public uint Register;
            public ulong Value;
        }
        public static bool ReadMsr(uint index, out uint eax, out uint edx) {
            if(driver == null) {
                eax = 0;
                edx = 0;
                return false;
            }
            ulong buffer = 0;
            bool result = driver.DeviceIOControl(Kernel32.IOCTL_OLS_READ_MSR, index, ref buffer);
            edx = (uint) ((buffer >> 32) & 0xFFFFFFFF);
            eax = (uint) (buffer & 0xFFFFFFFF);
            return result;
        }
        public static bool WriteMsr(uint index, uint eax, uint edx) {
            if(driver == null)
                return false;
            WriteMsrInput input = new() {
                Register = index,
                Value = ((ulong) edx << 32) | eax };
            return driver.DeviceIOControl(Kernel32.IOCTL_OLS_WRITE_MSR, input);
        }
#endregion
#region Peripheral Component Interconnect (PCI) Operations
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct ReadPciConfigInput {
            public uint PciAddress;
            public uint RegAddress;
        }
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct WritePciConfigInput {
            public uint PciAddress;
            public uint RegAddress;
            public uint Value;
        }
        public static uint GetPciAddress(byte bus, byte device, byte function) {
            return (uint) (((bus & 0xFF) << 8) | ((device & 0x1F) << 3) | (function & 7));
        }
        public static bool ReadPciConfig(uint pciAddress, uint regAddress, out uint value) {
            if(driver == null || (regAddress & 3) != 0) {
                value = 0;
                return false;
            }
            ReadPciConfigInput input = new() {
                PciAddress = pciAddress,
                RegAddress = regAddress };
            value = 0;
            return driver.DeviceIOControl(Kernel32.IOCTL_OLS_READ_PCI_CONFIG, input, ref value);
        }
        public static bool WritePciConfig(uint pciAddress, uint regAddress, uint value) {
            if(driver == null || (regAddress & 3) != 0)
                return false;
            WritePciConfigInput input = new() {
                PciAddress = pciAddress,
                RegAddress = regAddress,
                Value = value };
            return driver.DeviceIOControl(Kernel32.IOCTL_OLS_WRITE_PCI_CONFIG, input);
        }
#endregion
#region Memory Operations
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct ReadMemoryInput {
            public ulong Address;
            public uint UnitSize;
            public uint Count;
        }
        public static bool ReadMemory<T>(ulong address, ref T buffer) {
            if(driver == null)
                return false;
            ReadMemoryInput input = new() {
                Address = address,
                UnitSize = 1,
                Count = (uint) Marshal.SizeOf(buffer) };
            return driver.DeviceIOControl(Kernel32.IOCTL_OLS_READ_MEMORY, input, ref buffer);
        }
        public static bool ReadMemory<T>(ulong address, ref T[] buffer) {
            if(driver == null)
                return false;
            ReadMemoryInput input = new() {
                Address = address,
                UnitSize = (uint) Marshal.SizeOf(typeof(T)),
                Count = (uint) buffer.Length };
            return driver.DeviceIOControl(Kernel32.IOCTL_OLS_READ_MEMORY, input, ref buffer);
        }
#endregion
        }
}
