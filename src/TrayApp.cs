using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ClickCapture
{
    class TrayApp : ApplicationContext
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string AppName = "ClickCapture";

        readonly Settings settings = Settings.Load();
        readonly NotifyIcon tray = new NotifyIcon();
        readonly Control invoker = new Control();
        readonly KeyboardHook hook;
        readonly Icon icon;
        CaptureOverlay overlay;
        IntPtr prevForeground;
        ToolStripMenuItem miHotkey, miPaste, miSave, miStartup, miNotice;

        public TrayApp()
        {
            IntPtr force = invoker.Handle; // 핸들 생성(BeginInvoke 용)
            icon = LoadIcon();

            hook = new KeyboardHook(settings);
            hook.Triggered += delegate { invoker.BeginInvoke((Action)(() => StartCapture(0))); };
            try { hook.Install(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error); }

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("지금 캡처", null, delegate { StartCapture(300); });
            menu.Items.Add(new ToolStripSeparator());
            miHotkey = new ToolStripMenuItem("", null, delegate { EditHotkey(); });
            menu.Items.Add(miHotkey);
            miPaste = new ToolStripMenuItem("캡처 후 자동 붙여넣기 (Ctrl+V)", null, delegate { settings.AutoPaste = !settings.AutoPaste; settings.Save(); });
            miSave = new ToolStripMenuItem("PNG 파일로도 저장 (사진\\ClickCapture)", null, delegate { settings.SaveFile = !settings.SaveFile; settings.Save(); });
            miNotice = new ToolStripMenuItem("복사 완료 알림 표시", null, delegate { settings.ShowNotice = !settings.ShowNotice; settings.Save(); });
            miStartup = new ToolStripMenuItem("Windows 시작 시 자동 실행", null, delegate { ToggleStartup(); });
            menu.Items.Add(miPaste);
            menu.Items.Add(miSave);
            menu.Items.Add(miNotice);
            menu.Items.Add(miStartup);
            menu.Items.Add("저장 폴더 열기", null, delegate { OpenSaveFolder(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("종료", null, delegate { ExitThread(); });
            menu.Opening += delegate { RefreshMenu(); };

            tray.Icon = icon;
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) StartCapture(200); };
            RefreshMenu();
            tray.Text = AppName + " (" + settings.HotkeyText() + ")";
            tray.ShowBalloonTip(2500, AppName, settings.HotkeyText() + " 를 누르면 화면 캡처가 시작됩니다.\n클릭 → 클릭으로 영역을 고르면 클립보드에 복사됩니다.", ToolTipIcon.Info);
        }

        void RefreshMenu()
        {
            miHotkey.Text = "단축키 변경...  (현재: " + settings.HotkeyText() + ")";
            miPaste.Checked = settings.AutoPaste;
            miSave.Checked = settings.SaveFile;
            miNotice.Checked = settings.ShowNotice;
            miStartup.Checked = IsStartupEnabled();
        }

        void StartCapture(int delayMs)
        {
            if (overlay != null) return;
            if (delayMs > 0)
            {
                System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = delayMs };
                t.Tick += delegate { t.Stop(); t.Dispose(); StartCapture(0); };
                t.Start();
                return;
            }
            prevForeground = Native.GetForegroundWindow();
            Rectangle vs;
            Bitmap shot = CaptureOverlay.GrabScreen(out vs);
            overlay = new CaptureOverlay(shot, vs);
            overlay.Captured += OnCaptured;
            overlay.FormClosed += delegate { overlay = null; };
            overlay.Show();
        }

        void OnCaptured(Bitmap img)
        {
            string savedPath = null;
            try
            {
                using (MemoryStream png = new MemoryStream())
                {
                    img.Save(png, ImageFormat.Png);
                    DataObject data = new DataObject();
                    data.SetData(DataFormats.Bitmap, true, img);
                    data.SetData("PNG", false, png);
                    Clipboard.SetDataObject(data, true, 10, 100);
                }
                if (settings.SaveFile)
                {
                    Directory.CreateDirectory(Settings.SaveFolder);
                    savedPath = Path.Combine(Settings.SaveFolder, "Capture_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png");
                    img.Save(savedPath, ImageFormat.Png);
                }
            }
            catch (Exception ex)
            {
                tray.ShowBalloonTip(3000, AppName, "클립보드 복사 실패: " + ex.Message, ToolTipIcon.Error);
                img.Dispose();
                return;
            }

            int w = img.Width, h = img.Height;
            img.Dispose();

            if (settings.AutoPaste && prevForeground != IntPtr.Zero && Native.IsWindow(prevForeground))
            {
                IntPtr target = prevForeground;
                System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 150 };
                int step = 0;
                t.Tick += delegate
                {
                    if (step == 0) { Native.ForceForeground(target); step = 1; }
                    else { t.Stop(); t.Dispose(); Native.SendCtrlV(); }
                };
                t.Start();
            }

            if (settings.ShowNotice)
            {
                string msg = w + " × " + h + " 이미지가 클립보드에 복사되었습니다." + (settings.AutoPaste ? " (자동 붙여넣기)" : " Ctrl+V로 붙여넣으세요.");
                if (savedPath != null) msg += "\n저장: " + Path.GetFileName(savedPath);
                tray.ShowBalloonTip(1500, AppName, msg, ToolTipIcon.None);
            }
        }

        void EditHotkey()
        {
            if (hotkeyDialog != null) { hotkeyDialog.Activate(); return; } // 설정 창 중복 열림 방지
            hook.Enabled = false;
            using (HotkeyDialog d = new HotkeyDialog(settings))
            {
                hotkeyDialog = d;
                d.Icon = icon;
                if (d.ShowDialog() == DialogResult.OK)
                {
                    settings.Save();
                    tray.Text = AppName + " (" + settings.HotkeyText() + ")";
                    tray.ShowBalloonTip(1500, AppName, "단축키가 " + settings.HotkeyText() + " 로 변경되었습니다.", ToolTipIcon.Info);
                }
            }
            hotkeyDialog = null;
            hook.Enabled = true;
        }

        HotkeyDialog hotkeyDialog;

        static bool IsStartupEnabled()
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, false))
                return k != null && k.GetValue(AppName) != null;
        }

        void ToggleStartup()
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (k.GetValue(AppName) != null) k.DeleteValue(AppName, false);
                else k.SetValue(AppName, "\"" + Application.ExecutablePath + "\"");
            }
        }

        static void OpenSaveFolder()
        {
            Directory.CreateDirectory(Settings.SaveFolder);
            System.Diagnostics.Process.Start("explorer.exe", "\"" + Settings.SaveFolder + "\"");
        }

        // exe에 포함된 ClickCapture.ico 에서 현재 DPI에 맞는 크기를 골라 쓴다. 없으면 직접 그린 아이콘.
        static Icon LoadIcon()
        {
            try
            {
                using (System.IO.Stream st = typeof(TrayApp).Assembly.GetManifestResourceStream("ClickCapture.ico"))
                    if (st != null) return new Icon(st, SystemInformation.SmallIconSize);
            }
            catch { }
            return MakeIcon();
        }

        static Icon MakeIcon()
        {
            using (Bitmap b = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (SolidBrush bg = new SolidBrush(Color.FromArgb(0, 120, 215)))
                        g.FillEllipse(bg, 1, 1, 30, 30);
                    using (Pen p = new Pen(Color.White, 2.4f))
                    {
                        // 선택 영역 모서리 표시
                        g.DrawLines(p, new Point[] { new Point(8, 13), new Point(8, 8), new Point(13, 8) });
                        g.DrawLines(p, new Point[] { new Point(19, 24), new Point(24, 24), new Point(24, 19) });
                    }
                    using (SolidBrush w = new SolidBrush(Color.White))
                        g.FillEllipse(w, 13, 13, 6, 6);
                }
                IntPtr h = b.GetHicon();
                Icon tmp = Icon.FromHandle(h);
                Icon copy = (Icon)tmp.Clone();
                Native.DestroyIcon(h);
                return copy;
            }
        }

        protected override void ExitThreadCore()
        {
            hook.Dispose();
            tray.Visible = false;
            tray.Dispose();
            if (overlay != null) overlay.Close();
            base.ExitThreadCore();
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool created;
            using (Mutex m = new Mutex(true, "ClickCapture_SingleInstance_7F3A9C", out created))
            {
                if (!created)
                {
                    MessageBox.Show("ClickCapture가 이미 실행 중입니다. 작업 표시줄 트레이 아이콘을 확인하세요.", "ClickCapture", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Native.EnableDpiAwareness();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayApp());
            }
        }
    }
}
