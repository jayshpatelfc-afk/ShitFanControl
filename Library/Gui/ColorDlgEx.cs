using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using OmenMon.External;
namespace OmenMon.Library {
    public class ColorDialogEx : ColorDialog {
        private Action<int> Callback;
        public Point Position;
        public string Title = "";
        private const int ID_CANCEL = 0x0002;
        private int COLOR_MIX = 0x02CF;
        private int COLOR_CURRENT = 0x02C5;
        private IntPtr CurrentColor;
        public ColorDialogEx(Action<int> callback, string title = "") {
            this.AllowFullOpen = true;
            this.AnyColor = true;
            this.FullOpen = true;
            this.ShowHelp = false;
            this.SolidColorOnly = true;
            this.Callback = callback;
            this.Title = title;
        }
        protected override IntPtr HookProc(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam) {
            IntPtr result = base.HookProc(hWnd, msg, wParam, lParam);
            switch(msg) {
                case User32.WM_CTLCOLORSTATIC:
                    if(lParam == this.CurrentColor)
                        Callback(Os.GetPixel(this.CurrentColor, Point.Empty));
                    break;
                case User32.WM_INITDIALOG:
                    this.CurrentColor = User32.GetDlgItem(hWnd, COLOR_CURRENT);
                    User32.SetWindowPos(
                        hWnd,
                        User32.HWND_TOP,
                        this.Position.X, this.Position.Y,
                        0, 0,
                        User32.SWP_NOSIZE | User32.SWP_NOZORDER | User32.SWP_SHOWWINDOW);
                    User32.SetWindowText(hWnd, this.Title);
                    User32.ShowWindow(User32.GetDlgItem(hWnd, ID_CANCEL), User32.SW_HIDE);
                    User32.ShowWindow(User32.GetDlgItem(hWnd, COLOR_MIX), User32.SW_HIDE);
                    break;
            }
            return result;
        }
    }
}
