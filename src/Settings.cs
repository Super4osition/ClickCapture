using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ClickCapture
{
    /// 조합키 + 키 하나로 된 단축키.
    class Hotkey
    {
        public bool Ctrl, Alt, Shift, Win;
        public Keys Key;

        public Hotkey(bool ctrl, bool alt, bool shift, bool win, Keys key)
        {
            Ctrl = ctrl; Alt = alt; Shift = shift; Win = win; Key = key;
        }

        public static Hotkey DefaultCapture() { return new Hotkey(false, false, false, true, Keys.S); }
        public static Hotkey DefaultPen() { return new Hotkey(false, false, false, true, Keys.B); }

        public Hotkey Clone() { return new Hotkey(Ctrl, Alt, Shift, Win, Key); }

        public bool SameAs(Hotkey o)
        {
            return o != null && Ctrl == o.Ctrl && Alt == o.Alt && Shift == o.Shift && Win == o.Win && Key == o.Key;
        }

        public string Error() { return HotkeyRules.Error(Ctrl, Alt, Shift, Win, Key); }
        public string Warning() { return HotkeyRules.Warning(Ctrl, Alt, Shift, Win, Key); }

        public string Text()
        {
            List<string> p = new List<string>();
            if (Ctrl) p.Add("Ctrl");
            if (Alt) p.Add("Alt");
            if (Shift) p.Add("Shift");
            if (Win) p.Add("Win");
            p.Add(Settings.KeyName(Key));
            return string.Join("+", p.ToArray());
        }

        public override string ToString() { return Text(); }
    }

    class Settings
    {
        public Hotkey Capture = Hotkey.DefaultCapture();
        public Hotkey Pen = Hotkey.DefaultPen();
        public bool AutoPaste = false;
        public bool SaveFile = false;
        public bool ShowNotice = true;

        static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClickCapture"); } }
        static string FilePath { get { return Path.Combine(Dir, "settings.ini"); } }

        public static string SaveFolder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "ClickCapture"); }
        }

        public static string KeyName(Keys k)
        {
            if (k >= Keys.D0 && k <= Keys.D9) return ((int)(k - Keys.D0)).ToString();
            if (k == Keys.PrintScreen) return "PrintScreen";
            return k.ToString();
        }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                if (File.Exists(FilePath))
                {
                    foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
                    {
                        int i = line.IndexOf('=');
                        if (i <= 0) continue;
                        string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                        bool b = v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase);
                        Keys key;
                        switch (k)
                        {
                            // 캡처 단축키(이전 버전과 같은 이름 유지)
                            case "Ctrl": s.Capture.Ctrl = b; break;
                            case "Alt": s.Capture.Alt = b; break;
                            case "Shift": s.Capture.Shift = b; break;
                            case "Win": s.Capture.Win = b; break;
                            case "Key": if (Enum.TryParse(v, out key)) s.Capture.Key = key; break;
                            // 빨간펜 단축키
                            case "PenCtrl": s.Pen.Ctrl = b; break;
                            case "PenAlt": s.Pen.Alt = b; break;
                            case "PenShift": s.Pen.Shift = b; break;
                            case "PenWin": s.Pen.Win = b; break;
                            case "PenKey": if (Enum.TryParse(v, out key)) s.Pen.Key = key; break;
                            case "AutoPaste": s.AutoPaste = b; break;
                            case "SaveFile": s.SaveFile = b; break;
                            case "ShowNotice": s.ShowNotice = b; break;
                        }
                    }
                }
            }
            catch { }
            // 설정 파일을 직접 고쳐 잘못된 조합이 들어오면 기본값으로 되돌린다
            if (s.Capture.Error() != null) s.Capture = Hotkey.DefaultCapture();
            if (s.Pen.Error() != null) s.Pen = Hotkey.DefaultPen();
            if (s.Pen.SameAs(s.Capture)) s.Pen = Hotkey.DefaultPen();
            if (s.Pen.SameAs(s.Capture)) s.Pen = new Hotkey(false, true, false, true, Keys.B); // 캡처가 Win+B면 펜은 Alt+Win+B
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Ctrl=" + (Capture.Ctrl ? 1 : 0));
                sb.AppendLine("Alt=" + (Capture.Alt ? 1 : 0));
                sb.AppendLine("Shift=" + (Capture.Shift ? 1 : 0));
                sb.AppendLine("Win=" + (Capture.Win ? 1 : 0));
                sb.AppendLine("Key=" + Capture.Key);
                sb.AppendLine("PenCtrl=" + (Pen.Ctrl ? 1 : 0));
                sb.AppendLine("PenAlt=" + (Pen.Alt ? 1 : 0));
                sb.AppendLine("PenShift=" + (Pen.Shift ? 1 : 0));
                sb.AppendLine("PenWin=" + (Pen.Win ? 1 : 0));
                sb.AppendLine("PenKey=" + Pen.Key);
                sb.AppendLine("AutoPaste=" + (AutoPaste ? 1 : 0));
                sb.AppendLine("SaveFile=" + (SaveFile ? 1 : 0));
                sb.AppendLine("ShowNotice=" + (ShowNotice ? 1 : 0));
                File.WriteAllText(FilePath, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }
    }
}
