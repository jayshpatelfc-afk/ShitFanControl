using System;
using OmenMon.Hardware;
using OmenMon.Hardware.Ec;
using OmenMon.Library;
namespace OmenMon.Hardware.Platform {
    public interface IPlatformComponent {
        public PlatformData.AccessType GetAccessType();
        public PlatformData.DataSize GetDataSize();
        public PlatformData.LinkType GetLinkType();
        public string GetName();
        public void SetName(string name);
    }
    public interface IPlatformReadComponent : IPlatformComponent {
        public int GetConstraint();
        public int GetValue();
        public PlatformData.ValueTrend GetValueTrend();
        public void SetConstraint(int constraint);
        public bool Update();
    }
    public interface IPlatformWriteComponent : IPlatformComponent {
        public void SetValue(int value);
    }
    public interface IPlatformReadWriteComponent :
        IPlatformReadComponent, IPlatformWriteComponent {
    }
    public abstract class PlatformComponentAbstract : IPlatformReadWriteComponent {
        protected PlatformData.AccessType AccessType;
        protected int Constraint;
        protected string Name;
        protected PlatformData.DataSize Size;
        protected PlatformData.LinkType LinkType;
        public PlatformComponentAbstract(
            PlatformData.AccessType access = PlatformData.AccessType.Read) {
            this.AccessType = access;
        }
        public PlatformData.AccessType GetAccessType() {
            return this.AccessType;
        }
        public int GetConstraint() {
            return this.Constraint;
        }
        public PlatformData.DataSize GetDataSize() {
            return this.Size;
        }
        public PlatformData.LinkType GetLinkType() {
            return this.LinkType;
        }
        public virtual string GetName() {
            return this.Name;
        }
        public void SetConstraint(int constraint) {
            this.Constraint = constraint;
        }
        public virtual void SetName(string name) {
            this.Name = name;
        }
        protected int LastValue;
        protected int PreviousValue;
        protected virtual void AssertHasAccess(PlatformData.AccessType access) {
            if(!this.AccessType.HasFlag(access))
                throw new InvalidOperationException();
        }
        public virtual int GetValue() {
            AssertHasAccess(PlatformData.AccessType.Read);
            return this.LastValue;
        }
        public virtual PlatformData.ValueTrend GetValueTrend() {
            AssertHasAccess(PlatformData.AccessType.Read);
            return LastValue != PreviousValue ?
                LastValue > PreviousValue ?
                    PlatformData.ValueTrend.Ascending
                    : PlatformData.ValueTrend.Descending
                    : PlatformData.ValueTrend.Unchanged;
        }
        public virtual bool Update() {
            AssertHasAccess(PlatformData.AccessType.Read);
            try {
                int value = Read();
                if(value == 0 && this.PreviousValue != 0) {
                    this.PreviousValue = 0;
                    return false;
                }
                if(value <= this.Constraint) {
                    this.PreviousValue = this.LastValue;
                    this.LastValue = value;
                    return true;
                }
            } catch { }
                return false;
        }
        public virtual void SetValue(int value) {
            AssertHasAccess(PlatformData.AccessType.Write);
            Write(value);
            if(this.AccessType.HasFlag(PlatformData.AccessType.Read))
                Update();
        }
        protected abstract int Read();
        protected virtual void Write(int value) {
            return;
        }
    }
    public class EcComponent : PlatformComponentAbstract, IPlatformReadWriteComponent {
        protected byte Register;
        public EcComponent(
            byte register,
            PlatformData.AccessType access = PlatformData.AccessType.Read,
            PlatformData.DataSize size = PlatformData.DataSize.Byte,
            int constraint = int.MaxValue) {
            this.AccessType = access;
            this.Constraint = constraint;
            this.LinkType = PlatformData.LinkType.EmbeddedController;
            this.Register = register;
            this.Size = size;
            SetName();
        }
        public EcComponent(byte register, PlatformData.DataSize size)
            : this(register, PlatformData.AccessType.Read, size) {
        }
        public EcComponent(byte register, int constraint)
            : this(register, PlatformData.AccessType.Read, PlatformData.DataSize.Byte, constraint) {
        }
        public override void SetName(string name = "") {
            if(name != "")
                this.Name = name;
            else try {
                this.Name = Enum.GetName(typeof(EmbeddedControllerData.Register), this.Register);
            } catch {
                this.Name = "R" + Conv.GetString(this.Register, 3, 10);
            }
        }
        protected override int Read() {
            if(this.Size == PlatformData.DataSize.Byte)
                return Hw.EcGetByte(this.Register);
            else
                return Hw.EcGetWord(this.Register);
        }
        protected override void Write(int value) {
            if(this.Size == PlatformData.DataSize.Byte)
                Hw.EcSetByte(this.Register, (byte) value);
            else
                Hw.EcSetWord(this.Register, (ushort) value);
        }
    }
    public class WmiBiosTemperatureComponent : PlatformComponentAbstract, IPlatformReadComponent {
        public WmiBiosTemperatureComponent(int constraint = int.MaxValue) {
            this.AccessType = PlatformData.AccessType.Read;
            this.Constraint = constraint;
            this.LinkType = PlatformData.LinkType.WmiBios;
            this.Size = PlatformData.DataSize.Byte;
            SetName();
        }
        public override void SetName(string name = "") {
            if(name != "")
                this.Name = name;
            else
                this.Name = "BIOS";
        }
        protected override int Read() {
            return Hw.BiosGet(Hw.Bios.GetTemperature);
        }
    }
}
