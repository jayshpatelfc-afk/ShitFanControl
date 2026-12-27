using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using OmenMon.Library;
namespace OmenMon.Library.Locale {
#region Interface
    public interface ILocale : IDisposable {
        public LocaleData.Language GetLanguage();
        public LocaleData.Language GetLanguage(string languageName);
        public string GetLanguageName(LocaleData.Language language);
        public string[] GetLanguages();
        public void SetLanguage(LocaleData.Language language);
        public void SetLanguage(string languageName);
        public string Get(string messageId);
        public string GetDefault(string messageId);
    }
#endregion
    public abstract class LocaleAbstract : LocaleData, ILocale {
        protected Language lang;
        protected Dictionary<string, string>[] msg;
#region Initialization & Disposal
        public LocaleAbstract() {
            msg = new Dictionary<string, string>[GetLanguages().Length];
            foreach(string language in GetLanguages()) {
                msg[(int) GetLanguage(language)] =
                    new Dictionary<string, string>();
            }
            msg[(int) Language.Fallback] = msgFallback;
            SetLanguage(Language.Fallback);
        }
        public void Dispose() {
        }
#endregion
#region Language Retrieval & Setting Methods
        public virtual Language GetLanguage() {
            return this.lang;
        }
        public virtual Language GetLanguage(string languageName) {
            return (Language) Enum.Parse(typeof(Language), languageName);
        }
        public virtual string[] GetLanguages() {
            return Enum.GetNames(typeof(Language));
        }
        public virtual string GetLanguageName(Language language) {
            return Enum.GetName(typeof(Language), language);
        }
        public virtual void SetLanguage(Language language) {
            this.lang = language;
            if(language != Language.Fallback)
                Load(language);
        }
        public virtual void SetLanguage(string languageName) {
            SetLanguage(GetLanguage(languageName));
        }
#endregion
#region Localization Methods
        public virtual string Get(string messageId) {
            return GetDefault(messageId);
        }
        public virtual string GetDefault(string messageId) {
            string message;
            if(msg[(int) Language.Fallback].TryGetValue(messageId, out message))
                return message;
            else
                return messageId;
        }
        protected virtual void Load(Language language) {
            Load(language, false);
        }
        protected abstract void Load(Language language, bool showError);
    }
#endregion
    public sealed class Locale : LocaleAbstract, ILocale {
        private static readonly Locale instance = new Locale();
        private Locale() { }
        public static Locale Instance {
            get { return instance; }
        }
        protected override void Load(Language language, bool showError = false) {
            if(Config.FilePath != "" && File.Exists(Config.FilePath)) {
                try {
                    XmlDocument xml = new XmlDocument();
                    xml.Load(Config.FilePath);
                   XmlNodeList messages = xml.SelectNodes("OmenMon/Messages/String");
                   foreach(XmlNode node in messages)
                       msg[(int) language].Add(node.Attributes["Key"].Value, node.InnerText);
                } catch {
                    if(File.Exists(Config.FilePath) && showError)
                        App.Error("ErrLocaleLoad");
                }
            }
        }
        public override string Get(string messageId) {
            string message;
            if(msg[(int) lang].TryGetValue(messageId, out message))
                return message;
            else
                return base.Get(messageId);
        }
    }
}
