using System;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using OmenMon.Library;
namespace OmenMon.Hardware.Ec {
    public static class EmbeddedControllerMutex {
        private static Mutex m;
        public static void Close() {
            m?.Close(); }
        public static void Open() {
            m = CreateOrOpenExistingMutex(Config.LockPathEc);
            static Mutex CreateOrOpenExistingMutex(string name) {
                try {
                    MutexSecurity security = new MutexSecurity();
                    security.AddAccessRule(
                        new MutexAccessRule(
                            new SecurityIdentifier(WellKnownSidType.WorldSid, null),
                            MutexRights.FullControl, AccessControlType.Allow));
                    return new Mutex(false, name, out _, security);
                } catch(UnauthorizedAccessException) {
                    try {
                        return Mutex.OpenExisting(name, MutexRights.Synchronize);
                    } catch {
                    }
                }
                return null;
            }
        }
        public static void Release() {
            try {
                m?.ReleaseMutex();
            } catch {
            }
        }
        public static bool Wait(int timeout) {
            try {
                return m.WaitOne(timeout, false);
            } catch(AbandonedMutexException) {
                return true;
            } catch(InvalidOperationException) {
                return false;
            }
        }
    }
}
