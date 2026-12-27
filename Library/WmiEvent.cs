using System;
using System.Collections.Generic;
using Microsoft.Management.Infrastructure;
using OmenMon.Library;
namespace OmenMon.Library {
    public class WmiEvent : IDisposable {
        protected const string WMI_EVENT_NAMESPACE = "root\\subscription";
        protected const string WMI_EVENT_CLASS_BINDING = "__FilterToConsumerBinding";
        protected const string WMI_EVENT_CLASS_CONSUMER_CMD = "CommandLineEventConsumer";
        protected const string WMI_EVENT_CLASS_FILTER = "__EventFilter";
        protected const string WMI_EVENT_PROPERTY_BINDING_CONSUMER = "Consumer";
        protected const string WMI_EVENT_PROPERTY_BINDING_FILTER = "Filter";
        protected const string WMI_EVENT_PROPERTY_NAME = "Name";
        public enum BindingLookup {
            ByConsumer,
            ByFilter
        }
        public bool IsInitialized { get; protected set; }
        private CimSession session;
#region Initialization & Disposal
        public WmiEvent() {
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
#region Creation
        public bool CreateBinding(CimInstance consumer, CimInstance filter) {
            CimInstance instance = new CimInstance(this.session.GetClass(WMI_EVENT_NAMESPACE, WMI_EVENT_CLASS_BINDING));
            instance.CimInstanceProperties[WMI_EVENT_PROPERTY_BINDING_CONSUMER].Value = consumer;
            instance.CimInstanceProperties[WMI_EVENT_PROPERTY_BINDING_FILTER].Value = filter;
            this.session.CreateInstance(WMI_EVENT_NAMESPACE, instance);
            return false;
        }
        public CimInstance CreateConsumer(Dictionary<string, object> args) {
            return CreateInstance(WMI_EVENT_CLASS_CONSUMER_CMD, args);
        }
        public CimInstance CreateFilter(Dictionary<string, object> args) {
            return CreateInstance(WMI_EVENT_CLASS_FILTER, args);
        }
        public CimInstance CreateInstance(string className, Dictionary<string, object> args) {
            CimInstance instance = new CimInstance(this.session.GetClass(WMI_EVENT_NAMESPACE, className));
            try {
                foreach(string key in args.Keys)
                    instance.CimInstanceProperties[key].Value = args[key];
                return this.session.CreateInstance(WMI_EVENT_NAMESPACE, instance);
            } catch { }
            return null;
        }
#endregion
#region Deletion
        public bool DeleteBinding(string name, BindingLookup bindingLookup = BindingLookup.ByFilter) {
            try {
                int result = 0;
                foreach(CimInstance instance in (IEnumerable<CimInstance>) session.QueryInstances(
                    WMI_EVENT_NAMESPACE, "WQL", "REFERENCES OF " +
                        (bindingLookup == BindingLookup.ByConsumer ?
                            "{" + WMI_EVENT_CLASS_CONSUMER_CMD + "." + WMI_EVENT_PROPERTY_NAME + "='" + name + "'}"
                            : "{" + WMI_EVENT_CLASS_FILTER + "." + WMI_EVENT_PROPERTY_NAME + "='" + name + "'}")
                        + " WHERE ResultClass = " + WMI_EVENT_CLASS_BINDING)) {
                   result += DeleteInstance(instance) ? 0 : 1;
                return result == 0 ? true : false;
                }
            } catch {
            }
            return false;
        }
        public bool DeleteConsumer(string name) {
            return DeleteInstance(WMI_EVENT_CLASS_CONSUMER_CMD, name);
        }
        public bool DeleteFilter(string name) {
            return DeleteInstance(WMI_EVENT_CLASS_FILTER, name);
        }
        public bool DeleteInstance(string className, string name) {
            return DeleteInstance(className,
                new Dictionary<string, object>() {
                    [WMI_EVENT_PROPERTY_NAME] = name });
        }
        public bool DeleteInstance(string className, Dictionary<string, object> args) {
            CimInstance instance = new CimInstance(className, WMI_EVENT_NAMESPACE);
            foreach(string key in args.Keys)
                instance.CimInstanceProperties.Add(CimProperty.Create(key, args[key], CimFlags.Key));
            return DeleteInstance(instance);
        }
        public bool DeleteInstance(CimInstance instance) {
            try {
                this.session.DeleteInstance(WMI_EVENT_NAMESPACE, instance);
                return true;
            } catch { }
            return false;
        }
#endregion
#region Retrieval
        public CimInstance GetConsumer(string name) {
            return GetInstance(WMI_EVENT_CLASS_CONSUMER_CMD, name);
        }
        public CimInstance GetFilter(string name) {
            return GetInstance(WMI_EVENT_CLASS_FILTER, name);
        }
        public CimInstance GetInstance(string className, string name) {
            CimInstance instance = new CimInstance(className, WMI_EVENT_NAMESPACE);
            instance.CimInstanceProperties.Add(CimProperty.Create(WMI_EVENT_PROPERTY_NAME, name, CimFlags.Key));
            return this.session.GetInstance(WMI_EVENT_NAMESPACE, instance);
        }
#endregion
    }
}
