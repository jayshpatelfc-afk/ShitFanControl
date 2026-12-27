using System;
using System.Collections.Generic;
using Microsoft.Management.Infrastructure;
using OmenMon.Library;
namespace OmenMon.Hardware.Platform {
    public class WmiInfo : IDisposable {
        protected const string WMI_INFO_NAMESPACE = "root\\cimv2";
        protected const string WMI_INFO_CLASS_BASEBOARD = "Win32_BaseBoard";
        protected const string WMI_INFO_PROPERTY_TAG = "Tag";
        protected const string WMI_INFO_TAG_BASEBOARD = "Base Board";
        public bool IsInitialized { get; protected set; }
        private CimSession session;
#region Initialization & Disposal
        public WmiInfo() {
            if(!this.IsInitialized) {
                try {
                    this.session = CimSession.Create(null);
                    this.IsInitialized = true;
                } catch { }
            }
        }
        public void Close() {
            if(this.IsInitialized) {
                this.IsInitialized = false;
                try {
                    this.session.Dispose();
                } catch { }
            }
        }
        public void Dispose() {
            Close();
        }
#endregion
#region Retrieval
        public CimInstance GetInstance(
            string className,
            Dictionary<string, object> args,
            string scope = WMI_INFO_NAMESPACE) {
            CimInstance instance = new CimInstance(className, scope);
            foreach(string key in args.Keys)
                instance.CimInstanceProperties.Add(CimProperty.Create(key, args[key], CimFlags.Key));
            return this.session.GetInstance(scope, instance);
        }
        public CimInstance GetInstance(
            string className,
            string tag,
            string scope = WMI_INFO_NAMESPACE) {
            return GetInstance(className,
                new Dictionary<string, object>() {
                    [WMI_INFO_PROPERTY_TAG] = tag },
                scope);
        }
        public Dictionary<string, string> GetProperties(CimInstance instance) {
            Dictionary<string, string> properties =
                new Dictionary<string, string>();
            foreach(CimProperty prop in instance.CimInstanceProperties)
                properties[prop.Name] = prop.Value == null ? "" : prop.Value.ToString();
            return properties;
        }
        public Dictionary<string, string> GetProperties(
            string className,
            string tag,
            string scope = WMI_INFO_NAMESPACE) {
            using(CimInstance instance = GetInstance(className, tag, scope))
                return GetProperties(instance);
        }
        public Dictionary<string, string> GetBaseBoard() {
            return GetProperties(
                WMI_INFO_CLASS_BASEBOARD,
                WMI_INFO_TAG_BASEBOARD,
                WMI_INFO_NAMESPACE);
        }
#endregion
    }
}
