using System;
using OmenMon.Hardware.Bios;
using OmenMon.Hardware.Ec;
using OmenMon.Library;
namespace OmenMon.Hardware.Platform {
    public class Platform {
#region Data
        public byte LastMaxTemperature { get; private set; }
        public ISettings System { get; private set; }
        public IFanArray Fans { get; private set; }
        public IPlatformReadComponent[] Temperature { get; private set; }
        public bool[] TemperatureUse { get; private set; }
#endregion
#region Initialization
        public Platform() {
            InitSystem();
            InitFans();
            InitTemperature();
        }
        private void InitFans() {
            switch(this.System.GetProduct()) {
                case "?":
                case "8A13":
                case "8A14":
                default:
                    this.Fans = new FanArray(
                        new IFan[] {
                            new Fan(
                                BiosData.FanType.Cpu,
                                new EcComponent(
                                    (byte) EmbeddedControllerData.Register.SRP1,
                                    PlatformData.AccessType.Read | PlatformData.AccessType.Write),
                                new EcComponent(
                                    (byte) EmbeddedControllerData.Register.XGS1,
                                    PlatformData.AccessType.Read),
                                new EcComponent(
                                    (byte) EmbeddedControllerData.Register.XSS1,
                                    PlatformData.AccessType.Write),
                                new EcComponent(
                                    (byte) EmbeddedControllerData.Register.RPM1,
                                    PlatformData.AccessType.Read,
                                    PlatformData.DataSize.Word)),
                            new Fan(
                                BiosData.FanType.Gpu,
                                new EcComponent(
                                    (byte) EmbeddedControllerData.Register.SRP2,
                                    PlatformData.AccessType.Read | PlatformData.AccessType.Write),
                                new EcComponent(
                                    (byte) EmbeddedControllerData.Register.XGS2,
                                    PlatformData.AccessType.Read),
                                new EcComponent(
                                    (byte) EmbeddedControllerData.Register.XSS2,
                                    PlatformData.AccessType.Write),
                                new EcComponent(
                                    (byte) EmbeddedControllerData.Register.RPM3,
                                    PlatformData.AccessType.Read,
                                    PlatformData.DataSize.Word)) },
                        new EcComponent(
                            (byte) EmbeddedControllerData.Register.XFCD,
                            PlatformData.AccessType.Read | PlatformData.AccessType.Write),
                        new EcComponent(
                            (byte) EmbeddedControllerData.Register.OMCC,
                            PlatformData.AccessType.Read | PlatformData.AccessType.Write),
                        new EcComponent(
                            (byte) EmbeddedControllerData.Register.HPCM,
                            PlatformData.AccessType.Read | PlatformData.AccessType.Write),
                        new EcComponent(
                            (byte) EmbeddedControllerData.Register.SFAN,
                            PlatformData.AccessType.Read | PlatformData.AccessType.Write));
                    break;
            }
        }
        private void InitSystem() {
            this.System = new Settings();
        }
        private void InitTemperature() {
            this.Temperature = new IPlatformReadComponent[Config.TemperatureSensor.Count];
            this.TemperatureUse = new bool[Config.TemperatureSensor.Count];
            int i = 0;
            foreach(string name in Config.TemperatureSensor.Keys) {
                this.TemperatureUse[i] = Config.TemperatureSensor[name].Use;
                switch(Config.TemperatureSensor[name].Source) {
                    case PlatformData.LinkType.EmbeddedController:
                        this.Temperature[i++] = new EcComponent(
                            Config.TemperatureSensor[name].Register,
                            Config.MaxBelievableTemperature);
                        break;
                    case PlatformData.LinkType.WmiBios:
                        this.Temperature[i++] =
                            new WmiBiosTemperatureComponent(Config.MaxBelievableTemperature);
                        break;
                }
            }
        }
#endregion
#region Information Retrieval
        public byte GetMaxTemperature(bool forceUpdate = false) {
            if(forceUpdate)
                UpdateTemperature(true);
            this.LastMaxTemperature = 0;
            byte value;
            for(int i = 0; i < this.Temperature.Length; i++)
                if(this.TemperatureUse[i]
                    && (value = (byte) this.Temperature[i].GetValue())
                        > this.LastMaxTemperature)
                    this.LastMaxTemperature = value;
            return this.LastMaxTemperature;
        }
#endregion
#region Updates
        public void UpdateAll() {
            UpdateFans();
            UpdateSystem();
            UpdateTemperature();
        }
        public void UpdateFans() {
        }
        public void UpdateSystem() {
        }
        public void UpdateTemperature(bool onlyUsed = false) {
            for(int i = 0; i < Temperature.Length; i++)
                if(!onlyUsed || this.TemperatureUse[i])
                    this.Temperature[i].Update();
        }
#endregion
    }
}
