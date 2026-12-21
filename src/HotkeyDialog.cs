using System;
using System.Drawing;
using System.Windows.Forms;

namespace ClickCapture
{
    /// 조합키 체크박스 4개 + 키 선택 + 상태 표시 한 묶음.
    class HotkeyEditor : Panel
    {
        public event Action Changed;
        readonly CheckBox cCtrl = new CheckBox(), cAlt = new CheckBox(), cShift = new CheckBox(), cWin = new CheckBox();
        readonly ComboBox keyBox = new ComboBox();
        readonly Label status = new Label();
        string extraError;

        class KeyItem
        {
            public Keys Key;
            public KeyItem(Keys k) { Key = k; }
            public override string ToString() { return Settings.KeyName(Key); }
        }

        public HotkeyEditor()
        {
            Size = new Size(380, 100);
            int x = 0;
            foreach (CheckBox c in new CheckBox[] { cCtrl, cAlt, cShift, cWin })
            {
                c.AutoSize = true;
                c.Location = new Point(x, 2);
                c.CheckedChanged += delegate { OnChanged(); };
                Controls.Add(c);
                x += 62;
            }
            cCtrl.Text = "Ctrl"; cAlt.Text = "Alt"; cShift.Text = "Shift"; cWin.Text = "Win";

            Label plus = new Label { Text = "+", Location = new Point(250, 4), AutoSize = true };
            keyBox.DropDownStyle = ComboBoxStyle.DropDownList;
            keyBox.Location = new Point(268, 0);
            keyBox.Width = 100;
            foreach (Keys k in HotkeyRules.AllowedKeys) keyBox.Items.Add(new KeyItem(k));
            keyBox.SelectedIndexChanged += delegate { OnChanged(); };

            status.Location = new Point(0, 32);
            status.Size = new Size(375, 64);
            Controls.AddRange(new Control[] { plus, keyBox, status });
        }

        public Hotkey Value
        {
            get
            {
                Keys key = keyBox.SelectedItem == null ? Keys.S : ((KeyItem)keyBox.SelectedItem).Key;
                return new Hotkey(cCtrl.Checked, cAlt.Checked, cShift.Checked, cWin.Checked, key);
            }
            set
            {
                cCtrl.Checked = value.Ctrl; cAlt.Checked = value.Alt; cShift.Checked = value.Shift; cWin.Checked = value.Win;
                for (int i = 0; i < keyBox.Items.Count; i++)
                    if (((KeyItem)keyBox.Items[i]).Key == value.Key) { keyBox.SelectedIndex = i; break; }
                OnChanged();
            }
        }

        /// 다른 단축키와 겹치는 등, 이 편집기 밖에서 판단한 오류.
        public string ExtraError { set { extraError = value; UpdateStatus(); } }

        public string CurrentError { get { return Value.Error() ?? extraError; } }

        void OnChanged()
        {
            UpdateStatus();
            Action c = Changed;
            if (c != null) c();
        }

        public void UpdateStatus()
        {
            if (!Enabled) { status.Text = "사용 안 함"; status.ForeColor = SystemColors.GrayText; return; }
            Hotkey h = Value;
            string err = CurrentError, warn = err == null ? h.Warning() : null;
            string text = "단축키: " + h.Text();
            if (err != null) { text += "\n⛔ " + err; status.ForeColor = Color.FromArgb(200, 30, 30); }
            else if (warn != null) { text += "\n⚠ " + warn; status.ForeColor = Color.FromArgb(190, 110, 0); }
            else { text += "\n✔ 사용할 수 있는 조합입니다."; status.ForeColor = Color.FromArgb(0, 120, 60); }
            status.Text = text;
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            UpdateStatus();
        }
    }

    class HotkeyDialog : Form
    {
        readonly Settings s;
        readonly HotkeyEditor capEd = new HotkeyEditor(), penEd = new HotkeyEditor();

        public HotkeyDialog(Settings settings)
        {
            s = settings;
            Text = "ClickCapture - 단축키 설정";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Malgun Gothic", 9f);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(420, 320);
            TopMost = true;

            GroupBox gCap = new GroupBox { Text = "화면 캡처 (클릭 → 클릭)", Location = new Point(12, 10), Size = new Size(396, 130) };
            capEd.Location = new Point(10, 24);
            gCap.Controls.Add(capEd);

            GroupBox gPen = new GroupBox { Text = "빨간펜 (화면에 바로 그리기)", Location = new Point(12, 150), Size = new Size(396, 130) };
            penEd.Location = new Point(10, 24);
            gPen.Controls.Add(penEd);

            Button ok = new Button { Text = "확인", Location = new Point(150, 288), Width = 80 };
            Button cancel = new Button { Text = "취소", Location = new Point(236, 288), Width = 80, DialogResult = DialogResult.Cancel };
            Button def = new Button { Text = "기본값", Location = new Point(322, 288), Width = 80 };
            ok.Click += OnOk;
            def.Click += delegate
            {
                capEd.Value = Hotkey.DefaultCapture();
                penEd.Value = Hotkey.DefaultPen();
            };
            AcceptButton = ok; CancelButton = cancel;
            Controls.AddRange(new Control[] { gCap, gPen, ok, cancel, def });

            capEd.Changed += Validate2;
            penEd.Changed += Validate2;
            capEd.Value = s.Capture;
            penEd.Value = s.Pen;
            Validate2();
        }

        void Validate2()
        {
            bool clash = capEd.Value.SameAs(penEd.Value);
            penEd.ExtraError = clash ? "화면 캡처 단축키와 같습니다. 다른 조합을 고르세요." : null;
        }

        bool ConfirmWarning(HotkeyEditor ed, Hotkey old, string label)
        {
            Hotkey h = ed.Value;
            string warn = h.Warning();
            if (warn == null || h.SameAs(old)) return true; // 바꾸지 않았으면 다시 묻지 않는다
            return MessageBox.Show(this, "[" + label + "] " + warn + "\n\n그래도 이 단축키로 지정할까요?", "ClickCapture",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        void OnOk(object sender, EventArgs e)
        {
            string err = capEd.CurrentError;
            if (err == null) err = penEd.CurrentError;
            if (err != null)
            {
                MessageBox.Show(this, err, "ClickCapture", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!ConfirmWarning(capEd, s.Capture, "화면 캡처")) return;
            if (!ConfirmWarning(penEd, s.Pen, "빨간펜")) return;

            s.Capture = capEd.Value;
            s.Pen = penEd.Value;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
