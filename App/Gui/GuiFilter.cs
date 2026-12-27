using System;
using System.Windows.Forms;
using OmenMon.Library;
namespace OmenMon.AppGui {
    public class GuiFilter : IMessageFilter {
        private IntPtr LastId;
        private Gui.MessageParam LastParam;
        private GuiTray Context;
        public GuiFilter(GuiTray context) {
            this.Context = context;
        }
#region GUI Message Filter
        public bool PreFilterMessage(ref Message m) {
            if(m.Msg == Gui.MessageId) {
                if(m.WParam == LastId)
                    return true;
                switch((Gui.MessageParam) m.LParam) {
                    case Gui.MessageParam.AnotherInstance:
                        if(LastParam != Gui.MessageParam.Gui
                            && LastParam != Gui.MessageParam.Key)
                            Context.BringFocus();
                        break;
                    case Gui.MessageParam.Gui:
                        break;
                    case Gui.MessageParam.Key:
                        Context.Op.KeyHandler(LastParam);
                        break;
                }
                LastId = m.WParam;
                LastParam = (Gui.MessageParam) m.LParam;
                return true;
            }
            return false;
        }
#endregion
    }
}
