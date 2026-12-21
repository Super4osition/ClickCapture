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
        PenOverlay pen;
        IntPtr prevForeground;
        ToolStripMenuItem miPen, miHotkey, miPaste, miSave, miStartup, miNotice;

        public TrayApp()
        {
            IntPtr force = invoker.Handle; // 핸들 생성(BeginInvoke 용)
            icon = LoadIcon();

            hook = new KeyboardHook(settings);
            hook.CaptureTriggered += delegate { invoker.BeginInvoke((Action)OnCaptureHotkey); };
            hook.PenTriggered += delegate { invoker.BeginInvoke((Action)TogglePen); };
            try { hook.Install(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error); }

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("지금 캡처", null, delegate { StartCapture(300); });
            miPen = new ToolStripMenuItem("", null, delegate { StartPen(300); });
            menu.Items.Add(miPen);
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
            menu.Items.Add("사용법", null, delegate { ShowManual(); });
            menu.Items.Add("버전 정보", null, delegate { ShowAbout(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("종료", null, delegate { ExitThread(); });
            menu.Opening += delegate { RefreshMenu(); };

            tray.Icon = icon;
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) StartCapture(200); };
            RefreshMenu();
            UpdateTrayText();
            string penTip = "\n" + settings.Pen.Text() + ": 빨간펜(화면에 바로 그리기)";
            tray.ShowBalloonTip(2500, AppName, settings.Capture.Text() + ": 화면 캡처(클릭 → 클릭)" + penTip, ToolTipIcon.Info);
        }

        void RefreshMenu()
        {
            miPen.Text = "빨간펜  (" + settings.Pen.Text() + ")";
            miHotkey.Text = "단축키 변경...";
            miPaste.Checked = settings.AutoPaste;
            miSave.Checked = settings.SaveFile;
            miNotice.Checked = settings.ShowNotice;
            miStartup.Checked = IsStartupEnabled();
        }

        void UpdateTrayText()
        {
            string t = AppName + "\n캡처: " + settings.Capture.Text();
            t += "\n빨간펜: " + settings.Pen.Text();
            tray.Text = t.Length > 63 ? t.Substring(0, 63) : t; // NotifyIcon 글자 수 제한
        }

        void OnCaptureHotkey()
        {
            // 펜으로 그리는 중에 캡처 단축키를 누르면 그린 결과로 영역 캡처
            if (pen != null) { pen.RequestRegionCapture(); return; }
            StartCapture(0);
        }

        void TogglePen()
        {
            if (pen != null) { pen.Close(); return; } // 같은 단축키를 다시 누르면 끝내기
            StartPen(0);
        }

        void StartPen(int delayMs)
        {
            if (pen != null || overlay != null) return;
            if (delayMs > 0)
            {
                System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = delayMs };
                t.Tick += delegate { t.Stop(); t.Dispose(); StartPen(0); };
                t.Start();
                return;
            }
            prevForeground = Native.GetForegroundWindow();
            Rectangle vs;
            Bitmap shot = CaptureOverlay.GrabScreen(out vs);
            pen = new PenOverlay(shot, vs);
            pen.RegionCaptureRequested += delegate(Bitmap annotated)
            {
                overlay = new CaptureOverlay(annotated, vs);
                overlay.Captured += OnCaptured;
                overlay.FormClosed += delegate { overlay = null; };
                overlay.Show();
            };
            pen.FormClosed += delegate { pen = null; };
            pen.Show();
        }

        void StartCapture(int delayMs)
        {
            if (overlay != null || pen != null) return;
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
            using (HotkeyDialog d = new HotkeyDialog(settings))
            {
                hotkeyDialog = d;
                d.Icon = icon;
                if (d.ShowDialog() == DialogResult.OK)
                {
                    settings.Save();
                    UpdateTrayText();
                    string msg = "화면 캡처: " + settings.Capture.Text() + "\n빨간펜: " + settings.Pen.Text();
                    tray.ShowBalloonTip(1500, AppName, msg, ToolTipIcon.Info);
                }
            }
            hotkeyDialog = null;
        }

        HotkeyDialog hotkeyDialog;
        ManualDialog manualDialog;
        AboutDialog aboutDialog;

        void ShowManual()
        {
            if (manualDialog != null) { manualDialog.Activate(); return; }
            manualDialog = new ManualDialog(settings, icon);
            manualDialog.FormClosed += delegate { manualDialog = null; };
            manualDialog.Show();
            manualDialog.Activate();
        }

        void ShowAbout()
        {
            if (aboutDialog != null) { aboutDialog.Activate(); return; }
            aboutDialog = new AboutDialog(icon);
            aboutDialog.FormClosed += delegate { aboutDialog = null; };
            aboutDialog.Show();
            aboutDialog.Activate();
        }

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
            if (pen != null) pen.Close();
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
