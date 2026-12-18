using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ClickCapture
{
    class Settings
    {
        public bool Ctrl, Alt, Shift, Win = true;
        public Keys Key = Keys.S;
        public bool AutoPaste = false;
        public bool SaveFile = false;
        public bool ShowNotice = true;

        static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClickCapture"); } }
        static string FilePath { get { return Path.Combine(Dir, "settings.ini"); } }

        public static string SaveFolder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "ClickCapture"); }
        }

        public void ResetHotkey() { Ctrl = false; Alt = false; Shift = false; Win = true; Key = Keys.S; }

        public string HotkeyText()
        {
            List<string> p = new List<string>();
            if (Ctrl) p.Add("Ctrl");
            if (Alt) p.Add("Alt");
            if (Shift) p.Add("Shift");
            if (Win) p.Add("Win");
            p.Add(KeyName(Key));
            return string.Join("+", p.ToArray());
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
                if (!File.Exists(FilePath)) return s;
                foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                    bool b = v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase);
                    switch (k)
                    {
                        case "Ctrl": s.Ctrl = b; break;
                        case "Alt": s.Alt = b; break;
                        case "Shift": s.Shift = b; break;
                        case "Win": s.Win = b; break;
                        case "Key":
                            Keys key;
                            if (Enum.TryParse(v, out key)) s.Key = key;
                            break;
                        case "AutoPaste": s.AutoPaste = b; break;
                        case "SaveFile": s.SaveFile = b; break;
                        case "ShowNotice": s.ShowNotice = b; break;
                    }
                }
            }
            catch { }
            // 설정 파일을 직접 고쳐 잘못된 조합(예: Shift 없이 S 단독, Ctrl 같은 조합키 자체)이 들어오면 기본값으로 되돌린다
            if (HotkeyRules.Error(s.Ctrl, s.Alt, s.Shift, s.Win, s.Key) != null) s.ResetHotkey();
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Ctrl=" + (Ctrl ? 1 : 0));
                sb.AppendLine("Alt=" + (Alt ? 1 : 0));
                sb.AppendLine("Shift=" + (Shift ? 1 : 0));
                sb.AppendLine("Win=" + (Win ? 1 : 0));
                sb.AppendLine("Key=" + Key);
                sb.AppendLine("AutoPaste=" + (AutoPaste ? 1 : 0));
                sb.AppendLine("SaveFile=" + (SaveFile ? 1 : 0));
                sb.AppendLine("ShowNotice=" + (ShowNotice ? 1 : 0));
                File.WriteAllText(FilePath, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }
    }
}
