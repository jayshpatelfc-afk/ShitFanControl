using System;
using OmenMon.Driver;
using OmenMon.Library;
namespace OmenMon.Hardware.Ec {
#region Interface
    public interface IEmbeddedController : IDisposable {
        public bool IsInitialized { get; }
        public void Initialize();
        public void Close();
        public bool Request(int timeout);
        public void Release();
        public byte ReadByte(byte register);
        public ushort ReadWord(byte register);
        public void WriteByte(byte register, byte value);
        public void WriteWord(byte register, ushort value);
    }
#endregion
    public abstract class EmbeddedControllerAbstract
        : EmbeddedControllerData, IEmbeddedController {
        public bool IsInitialized { get; protected set; }
        protected int WaitReadFailCount = 0;
#region Abstract Methods
        public abstract void Initialize();
        public abstract void Close();
        public abstract bool Request(int timeout);
        public abstract void Release();
        protected abstract byte ReadIoPort(Port port);
        protected abstract void WriteIoPort(Port port, byte value);
        public virtual void Dispose() {
            Close();
        }
#endregion
#region Public Read & Write Methods
        public virtual byte ReadByte(byte register) {
            int count = 0;
            byte value = 0;
            while(count < Config.EcRetryLimit) {
                if(ReadByteImpl(register, out value))
                    return value;
                count++;
            }
            return value;
        }
        public virtual ushort ReadWord(byte register) {
            int count = 0;
            ushort value = 0;
            while(count < Config.EcRetryLimit) {
                if(ReadWordImpl(register, out value))
                    return (ushort) value;
                count++;
            }
            return (ushort) value;
        }
        public virtual void WriteByte(byte register, byte value) {
            int count = 0;
            while(count < Config.EcRetryLimit) {
                if(WriteByteImpl(register, value))
                    return;
                count++;
            }
        }
        public virtual void WriteWord(byte register, ushort value) {
            int count = 0;
            while(count < Config.EcRetryLimit) {
                if(WriteWordImpl(register, value))
                    return;
                count++;
            }
        }
#endregion
#region Protected Read & Write Implementation Methods
        protected bool ReadByteImpl(byte register, out byte value) {
            if(WaitWrite()) {
                WriteIoPort(Port.Command, (byte) Command.Read);
                if(WaitWrite()) {
                    WriteIoPort(Port.Data, register);
                    if(WaitWrite() && WaitRead()) {
                        value = ReadIoPort(Port.Data);
                        return true;
                    }
                }
            }
            value = 0;
            return false;
        }
        protected bool ReadWordImpl(byte register, out ushort value) {
            byte result = 0;
            value = 0;
            if(!ReadByteImpl(register, out result))
                return false;
            value = result;
            if(!ReadByteImpl((byte) (register + 1), out result))
                return false;
            value |= (ushort) (result << 8);
            return true;
        }
        protected bool WriteByteImpl(byte register, byte value) {
            if(WaitWrite()) {
                WriteIoPort(Port.Command, (byte) Command.Write);
                if(WaitWrite()) {
                    WriteIoPort(Port.Data, register);
                    if(WaitWrite()) {
                        WriteIoPort(Port.Data, value);
                        return true;
                    }
                }
            }
            return false;
        }
        protected bool WriteWordImpl(byte register, ushort value) {
            byte high = (byte) (value >> 8);
            byte low = (byte) value;
            if(!WriteByteImpl(register, low))
                return false;
            if(!WriteByteImpl((byte) (register + 1), high))
                return false;
            return true;
        }
#endregion
#region Protected Wait Methods
        protected bool Wait(Status status, bool isSet) {
            for (int i = 0; i < Config.EcWaitLimit; i++) {
                byte value = ReadIoPort(Port.Command);
                if(isSet)
                    value = (byte) ~value;
                if(((byte) status & value) == 0)
                    return true;
            }
            return false;
        }
        protected bool WaitRead() {
            if(WaitReadFailCount > Config.EcFailLimit) {
                return true;
            } else if(Wait(Status.OutFull, true)) {
                WaitReadFailCount = 0;
                return true;
            } else {
                WaitReadFailCount++;
                return false;
            }
        }
        protected bool WaitWrite() {
            return Wait(Status.InFull, false);
        }
#endregion
    }
#region Driver Implementation
    public sealed class EmbeddedController : EmbeddedControllerAbstract, IEmbeddedController {
        private static readonly EmbeddedController instance = new EmbeddedController();
        private EmbeddedController() { }
        public static EmbeddedController Instance {
            get { return instance; }
        }
        public override void Initialize() {
            if(!this.IsInitialized) {
                Ring0.Open();
                if(Ring0.IsOpen) {
                    this.IsInitialized = true;
                    EmbeddedControllerMutex.Open();
                } else {
                    App.Error(Ring0.GetStatus());
                }
            }
        }
        public override void Close() {
            if(this.IsInitialized) {
                this.IsInitialized = false;
                try {
                    EmbeddedControllerMutex.Close();
                } catch {
                }
                try {
                    Ring0.Close();
                } catch {
                }
            }
        }
        public override bool Request(int timeout) {
            return EmbeddedControllerMutex.Wait(timeout);
        }
        public override void Release() {
            EmbeddedControllerMutex.Release();
        }
        protected override byte ReadIoPort(Port port) {
            return Ring0.ReadIoPort((uint) port);
        }
        protected override void WriteIoPort(Port port, byte value) {
            Ring0.WriteIoPort((uint) port, value);
        }
    }
#endregion
}
