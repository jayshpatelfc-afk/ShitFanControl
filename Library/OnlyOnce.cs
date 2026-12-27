using System;
using System.IO;
using OmenMon.Library;
namespace OmenMon.Library {
    public class OnlyOnce {
        private readonly string FileName;
        private bool IsChecked;
        private bool IsFirstTime;
        public OnlyOnce(string name) {
            FileName = Config.OnlyOncePath + "\\" + name + Config.OnlyOnceFileExt;
            if(IsFirstTime = Check())
                Set();
        }
        public bool Check() {
            if(!IsChecked) {
                try {
                    IsFirstTime = !File.Exists(FileName);
                } catch {
                } finally {
                    IsChecked = true;
                }
            }
            return IsFirstTime;
        }
        private void Set() {
            try {
                File.Create(FileName).Close();
                Os.RemoveOnReboot(FileName);
            } catch { }
        }
    }
}
