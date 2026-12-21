using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ClickCapture
{
    static class AppInfo
    {
        public const string Name = "ClickCapture";
        public const string Developer = "Super4osition";
        public const string RepoUrl = "https://github.com/Super4osition/ClickCapture";
        public static string Version { get { return Application.ProductVersion; } } // AssemblyInformationalVersion

        public static Bitmap LoadLogo(int size)
        {
            // .ico의 큰 크기는 PNG로 압축돼 있어 Icon.ToBitmap()이 깨뜨린다 → 별도 PNG 리소스를 쓴다
            try
            {
                using (Stream st = typeof(AppInfo).Assembly.GetManifestResourceStream("ClickCapture.png"))
                    if (st != null) using (Bitmap b = new Bitmap(st)) return new Bitmap(b, size, size);
            }
            catch { }
            return null;
        }
    }

    /// 간단한 소개 + 사용법. 현재 설정된 단축키를 그대로 보여준다.
    class ManualDialog : Form
    {
        readonly RichTextBox box = new RichTextBox();
        readonly Font bodyFont = new Font("Malgun Gothic", 10f);
        readonly Font headFont = new Font("Malgun Gothic", 11.5f, FontStyle.Bold);
        readonly Font titleFont = new Font("Malgun Gothic", 15f, FontStyle.Bold);

        public ManualDialog(Settings s, Icon icon)
        {
            Text = AppInfo.Name + " - 사용법";
            Icon = icon;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Malgun Gothic", 9f);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(560, 620);
            MinimizeBox = false;
            TopMost = true;

            box.ReadOnly = true;
            box.BorderStyle = BorderStyle.None;
            box.BackColor = SystemColors.Window;
            box.Dock = DockStyle.Fill;
            box.DetectUrls = false;
            Panel pad = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 14, 10, 0), BackColor = SystemColors.Window };
            pad.Controls.Add(box);

            Button close = new Button { Text = "닫기", Width = 90, Height = 30, DialogResult = DialogResult.Cancel };
            Panel bottom = new Panel { Dock = DockStyle.Bottom, Height = 48, Width = ClientSize.Width };
            close.Location = new Point(bottom.Width - close.Width - 14, 9);
            close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            bottom.Controls.Add(close);
            CancelButton = close;
            close.Click += delegate { Close(); }; // 모달이 아닌 창은 DialogResult만으로 닫히지 않는다

            Controls.Add(bottom);
            Controls.Add(pad);
            pad.BringToFront(); // 아래 버튼 영역을 뺀 나머지를 채우도록
            Fill(s);
        }

        void Add(string text, Font f) { box.SelectionFont = f; box.AppendText(text); }
        void Title(string t) { Add(t + "\n", titleFont); }
        void Head(string t) { Add("\n" + t + "\n", headFont); }
        void Line(string t) { Add(t + "\n", bodyFont); }

        void Fill(Settings s)
        {
            string cap = s.Capture.Text(), pen = s.Pen.Text();

            Title(AppInfo.Name + "  v" + AppInfo.Version);
            Line("단축키 하나와 클릭 두 번으로 화면 영역을 캡처해 클립보드에 복사하고,");
            Line("화면 위에 바로 그림을 그릴 수 있는 Windows 트레이 앱입니다.");

            Head("■ 화면 캡처  (" + cap + ")");
            Line("1. " + cap + " 를 누르면 화면이 멈추고 어두워집니다.");
            Line("2. 시작점을 클릭하고 끝점을 클릭합니다. (누른 채 드래그해도 됩니다)");
            Line("3. 선택한 영역이 클립보드에 복사됩니다. 원하는 곳에서 Ctrl+V");
            Line("   · 우클릭: 영역 다시 선택     · Esc: 취소");

            Head("■ 빨간펜  (" + pen + ")");
            Line("화면을 멈추고 그 위에 마우스로 바로 그립니다. " + pen + " 를 다시 누르면 끝납니다.");
            Line("   · 왼쪽 드래그: 그리기 (Shift를 누른 채 시작하면 직선)");
            Line("   · 1 ~ 5: 빨강 · 파랑 · 초록 · 형광펜 · 검정");
            Line("   · 마우스 휠 / + - : 굵기 조절");
            Line("   · Ctrl+Z: 되돌리기     · E: 모두 지우기");
            Line("   · Enter 또는 " + cap + ": 그린 화면에서 영역을 골라 클립보드에 복사");
            Line("   · Esc / 우클릭: 끝내기     · H: 도움말 표시");

            Head("■ 트레이 메뉴 (아이콘 우클릭)");
            Line("   · 단축키 변경: 캡처·빨간펜 단축키를 바꿉니다.");
            Line("   · 캡처 후 자동 붙여넣기: 캡처 직전에 쓰던 창에 바로 붙여넣습니다.");
            Line("   · PNG 파일로도 저장: 사진\\ClickCapture 폴더에 함께 저장합니다.");
            Line("   · Windows 시작 시 자동 실행");
            Line("   · 트레이 아이콘을 왼쪽 클릭해도 캡처가 시작됩니다.");

            Head("■ 참고");
            Line("   · 실행 중에는 " + cap + ", " + pen + " 의 Windows 기본 기능 대신 ClickCapture가 동작합니다.");
            Line("   · 관리자 권한 창이 앞에 있으면 단축키가 동작하지 않을 수 있습니다.");
            Line("   · 설정 파일: %APPDATA%\\ClickCapture\\settings.ini");

            box.SelectionStart = 0;
            box.ScrollToCaret();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { bodyFont.Dispose(); headFont.Dispose(); titleFont.Dispose(); }
            base.Dispose(disposing);
        }
    }

    class AboutDialog : Form
    {
        public AboutDialog(Icon icon)
        {
            Text = AppInfo.Name + " - 버전 정보";
            Icon = icon;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Malgun Gothic", 9.5f);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(380, 220);
            TopMost = true;

            PictureBox logo = new PictureBox { Location = new Point(22, 24), Size = new Size(80, 80), SizeMode = PictureBoxSizeMode.Zoom };
            logo.Image = AppInfo.LoadLogo(128);

            Label name = new Label { Text = AppInfo.Name, Location = new Point(120, 22), AutoSize = true, Font = new Font("Malgun Gothic", 16f, FontStyle.Bold) };
            Label ver = new Label { Text = "버전 " + AppInfo.Version, Location = new Point(122, 62), AutoSize = true };
            Label dev = new Label { Text = "개발자 : " + AppInfo.Developer, Location = new Point(122, 86), AutoSize = true };
            LinkLabel link = new LinkLabel { Text = AppInfo.RepoUrl.Replace("https://", ""), Location = new Point(122, 110), AutoSize = true };
            link.LinkClicked += delegate { try { Process.Start(AppInfo.RepoUrl); } catch { } };
            Label copy = new Label { Text = "© 2026 " + AppInfo.Developer, Location = new Point(122, 140), AutoSize = true, ForeColor = SystemColors.GrayText };

            Button ok = new Button { Text = "확인", Width = 90, Height = 30, Location = new Point(270, 176), DialogResult = DialogResult.OK };
            AcceptButton = ok; CancelButton = ok;
            ok.Click += delegate { Close(); };
            Controls.AddRange(new Control[] { logo, name, ver, dev, link, copy, ok });
        }
    }
}
