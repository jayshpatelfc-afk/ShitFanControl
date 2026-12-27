using System;
using Microsoft.Management.Infrastructure;
using OmenMon.Library;
namespace OmenMon.Hardware.Bios {
#region Interface
    public interface IBios : IDisposable {
        public bool IsInitialized { get; }
        public void Initialize();
        public void Close();
        public int Send(
            BiosData.Cmd command,
            uint commandType,
            byte[] inData,
            byte outDataSize,
            out byte[] outData);
        public int Send(
            BiosData.Cmd command,
            uint commandType,
            byte[] inData);
    }
#endregion
    public class BiosException : Exception {
        public BiosException(string message) : base(message) { }
    }
    public class Bios : BiosData, IBios {
#region Constants & Variables
        public bool IsInitialized { get; protected set; }
        private CimSession session;
        private CimInstance biosData, biosMethods;
#endregion
#region Initialization & Disposal
        private static readonly Bios instance = new Bios();
        protected Bios() { }
        public static Bios Instance {
            get { return instance; }
        }
        public void Initialize() {
            if(!this.IsInitialized) {
                try {
                    this.session = CimSession.Create(null);
                    this.biosData = new CimInstance(this.session.GetClass(BIOS_NAMESPACE, BIOS_DATA));
                    this.biosData.CimInstanceProperties["Sign"].Value = Sign;
                    this.biosMethods = new CimInstance(BIOS_METHOD_CLASS, BIOS_NAMESPACE);
                    this.biosMethods.CimInstanceProperties.Add(CimProperty.Create("InstanceName", BIOS_METHOD_INSTANCE, CimFlags.Key));
                    this.biosMethods = session.GetInstance(BIOS_NAMESPACE, this.biosMethods);
                    this.IsInitialized = true;
                 } catch {
                 }
            }
        }
        public void Close() {
            if(this.IsInitialized) {
                this.IsInitialized = false;
                try {
                    this.biosData.Dispose();
                    this.biosMethods.Dispose();
                    this.session.Dispose();
                } catch {
                }
            }
        }
        public void Dispose() {
            Close();
        }
#endregion
        public int Send(
            BiosData.Cmd command,
            uint commandType,
            byte[] inData,
            byte outDataSize,
            out byte[] outData) {
            outData = new byte[outDataSize];
            try {
                using(CimInstance input = new CimInstance(biosData)) {
                    input.CimInstanceProperties["Command"].Value = command;
                    input.CimInstanceProperties["CommandType"].Value = commandType;
                    if(inData == null) {
                        input.CimInstanceProperties["Size"].Value = 0;
                    } else {
                        input.CimInstanceProperties[BIOS_DATA_FIELD].Value = inData;
                        input.CimInstanceProperties["Size"].Value = inData.Length;
                    }
                    CimMethodParametersCollection methodParams = new();
                    methodParams.Add(CimMethodParameter.Create("InData", input, CimType.Instance, CimFlags.In));
                    CimMethodResult result = this.session.InvokeMethod(
                        this.biosMethods, BIOS_METHOD + Convert.ToString(outDataSize), methodParams);
                    using(CimInstance resultData = result.OutParameters["OutData"].Value as CimInstance) {
                        input.Dispose();
                        methodParams.Dispose();
                        result.Dispose();
                        if(outDataSize != 0)
                            outData = resultData.CimInstanceProperties["Data"].Value as byte[];
                        return Convert.ToInt32(resultData.CimInstanceProperties[BIOS_RETURN_CODE_FIELD].Value);
                    }
                }
            } catch {
                return -1;
            }
        }
        public int Send(
            BiosData.Cmd command,
            uint commandType,
            byte[] inData) {
            byte[] outData = new byte[0];
            return Send(command, commandType, inData, 0, out outData);
        }
        public void Check(int code, bool force = false) {
            if(!force && !Config.BiosErrorReporting)
                return;
            switch(code) {
                case 0:
                    break;
                case -1:
                    throw new BiosException(Config.GetError("ErrBiosCall|ErrBiosSend"));
                case 3:
                    throw new BiosException(Config.GetError("ErrBiosCall|ErrBiosSendCommand"));
                case 5:
                    throw new BiosException(Config.GetError("ErrBiosCall|ErrBiosSendSize"));
                default:
                    throw new BiosException(String.Format(Config.GetError("ErrBiosCall|ErrBiosSendUnknown"), code));
            }
        }
    }
}
