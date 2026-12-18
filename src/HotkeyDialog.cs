using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ClickCapture
{
    class HotkeyDialog : Form
    {
        readonly CheckBox cCtrl = new CheckBox(), cAlt = new CheckBox(), cShift = new CheckBox(), cWin = new CheckBox();
        readonly ComboBox keyBox = new ComboBox();
        readonly Label preview = new Label();
        readonly Settings s;

        class KeyItem
        {
            public Keys Key;
            public KeyItem(Keys k) { Key = k; }
            public override string ToString() { return Settings.KeyName(Key); }
        }

        public HotkeyDialog(Settings settings)
        {
            s = settings;
            Text = "ClickCapture - 단축키 설정";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Malgun Gothic", 9f);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(380, 226);
            TopMost = true;

            Label l1 = new Label { Text = "조합키:", Location = new Point(16, 20), AutoSize = true };
            int x = 80;
            foreach (CheckBox c in new CheckBox[] { cCtrl, cAlt, cShift, cWin })
            {
                c.AutoSize = true;
                c.Location = new Point(x, 18);
                c.CheckedChanged += delegate { UpdatePreview(); };
                Controls.Add(c);
                x += 70;
            }
            cCtrl.Text = "Ctrl"; cAlt.Text = "Alt"; cShift.Text = "Shift"; cWin.Text = "Win";

            Label l2 = new Label { Text = "키:", Location = new Point(16, 58), AutoSize = true };
            keyBox.DropDownStyle = ComboBoxStyle.DropDownList;
            keyBox.Location = new Point(80, 54);
            keyBox.Width = 140;
            foreach (Keys k in HotkeyRules.AllowedKeys) keyBox.Items.Add(new KeyItem(k));
            keyBox.SelectedIndexChanged += delegate { UpdatePreview(); };

            preview.Location = new Point(16, 92);
            preview.Size = new Size(350, 80);

            Button ok = new Button { Text = "확인", Location = new Point(110, 186), Width = 80, DialogResult = DialogResult.None };
            Button cancel = new Button { Text = "취소", Location = new Point(196, 186), Width = 80, DialogResult = DialogResult.Cancel };
            Button def = new Button { Text = "기본값", Location = new Point(282, 186), Width = 80 };
            ok.Click += OnOk;
            def.Click += delegate { Apply(false, false, false, true, Keys.S); };
            AcceptButton = ok; CancelButton = cancel;

            Controls.AddRange(new Control[] { l1, l2, keyBox, preview, ok, cancel, def });
            Apply(s.Ctrl, s.Alt, s.Shift, s.Win, s.Key);
        }

        void Apply(bool ctrl, bool alt, bool shift, bool win, Keys key)
        {
            cCtrl.Checked = ctrl; cAlt.Checked = alt; cShift.Checked = shift; cWin.Checked = win;
            for (int i = 0; i < keyBox.Items.Count; i++)
                if (((KeyItem)keyBox.Items[i]).Key == key) { keyBox.SelectedIndex = i; break; }
            UpdatePreview();
        }

        Keys SelectedKey { get { return keyBox.SelectedItem == null ? Keys.S : ((KeyItem)keyBox.SelectedItem).Key; } }

        string CurError() { return HotkeyRules.Error(cCtrl.Checked, cAlt.Checked, cShift.Checked, cWin.Checked, SelectedKey); }
        string CurWarning() { return HotkeyRules.Warning(cCtrl.Checked, cAlt.Checked, cShift.Checked, cWin.Checked, SelectedKey); }

        void UpdatePreview()
        {
            Settings t = new Settings { Ctrl = cCtrl.Checked, Alt = cAlt.Checked, Shift = cShift.Checked, Win = cWin.Checked, Key = SelectedKey };
            string text = "단축키: " + t.HotkeyText();
            string err = CurError(), warn = err == null ? CurWarning() : null;
            if (err != null) { text += "\n⛔ " + err; preview.ForeColor = Color.FromArgb(200, 30, 30); }
            else if (warn != null) { text += "\n⚠ " + warn; preview.ForeColor = Color.FromArgb(190, 110, 0); }
            else { text += "\n✔ 사용할 수 있는 조합입니다."; preview.ForeColor = Color.FromArgb(0, 120, 60); }
            preview.Text = text;
        }

        void OnOk(object sender, EventArgs e)
        {
            string err = CurError();
            if (err != null)
            {
                MessageBox.Show(this, err, "ClickCapture", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string warn = CurWarning();
            bool unchanged = cCtrl.Checked == s.Ctrl && cAlt.Checked == s.Alt && cShift.Checked == s.Shift && cWin.Checked == s.Win && SelectedKey == s.Key;
            if (warn != null && !unchanged && MessageBox.Show(this, warn + "\n\n그래도 이 단축키로 지정할까요?", "ClickCapture",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            s.Ctrl = cCtrl.Checked; s.Alt = cAlt.Checked; s.Shift = cShift.Checked; s.Win = cWin.Checked; s.Key = SelectedKey;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
