using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ClickCapture
{
    /// 즉석 빨간펜: 화면을 멈춘 상태로 덮고 그 위에 마우스로 그린다.
    class PenOverlay : Form
    {
        /// 그린 결과(전체 화면 이미지)로 영역 캡처를 하고 싶을 때. 이미지 소유권은 받는 쪽으로 넘어간다.
        public event Action<Bitmap> RegionCaptureRequested;

        class Stroke
        {
            public Color Color;
            public float Width;
            public List<Point> Points = new List<Point>();
            public bool Straight;
        }

        static readonly Color[] Palette =
        {
            Color.FromArgb(235, 30, 30),    // 1 빨강
            Color.FromArgb(30, 110, 235),   // 2 파랑
            Color.FromArgb(20, 170, 70),    // 3 초록
            Color.FromArgb(110, 255, 220, 0), // 4 형광펜(반투명 노랑)
            Color.FromArgb(20, 20, 20),     // 5 검정
        };
        static readonly string[] PaletteName = { "빨강", "파랑", "초록", "형광펜", "검정" };

        readonly Bitmap shot;      // 원본 화면
        readonly Bitmap committed; // 원본 + 완성된 획
        readonly Rectangle vs;
        readonly List<Stroke> strokes = new List<Stroke>();
        Stroke current;
        int colorIndex = 0;
        float baseWidth = 4f;
        float scale = 1f;          // 모니터 배율(96dpi = 1)
        string toast;              // 잠깐 보여줄 상태 문구(색·굵기 변경 등)
        Point toastAt;
        readonly Timer toastTimer = new Timer { Interval = 900 };
        bool showHelp = true;
        Rectangle helpRect;        // 도움말 위치(펜을 켠 모니터 상단, 켤 때 한 번 정함)
        readonly Timer helpTimer = new Timer { Interval = 4000 };
        readonly Font hintFont = new Font("Malgun Gothic", 14f, FontStyle.Bold, GraphicsUnit.Pixel);

        const string Help = "빨간펜   ·   1~5 색   ·   휠 굵기   ·   Shift 직선   ·   Ctrl+Z 되돌리기   ·   E 모두 지우기   ·   Enter 영역 복사   ·   Esc/우클릭 끝내기";

        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);

        public PenOverlay(Bitmap screenshot, Rectangle virtualScreen)
        {
            shot = screenshot;
            vs = virtualScreen;
            committed = new Bitmap(shot.Width, shot.Height, PixelFormat.Format32bppPArgb);
            Redraw();

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            Bounds = vs;
            TopMost = true;
            ShowInTaskbar = false;
            KeyPreview = true;
            Cursor = Cursors.Cross;
            BackColor = Color.Black;
            Text = "ClickCapture - 빨간펜";
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);

            toastTimer.Tick += delegate { toastTimer.Stop(); InvalidateToast(); toast = null; };
            helpTimer.Tick += delegate { helpTimer.Stop(); showHelp = false; Invalidate(HelpRect()); };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, vs.X, vs.Y, vs.Width, vs.Height, Native.SWP_SHOWWINDOW);
            Native.ForceForeground(Handle);
            Activate();
            try { uint dpi = GetDpiForWindow(Handle); if (dpi > 0) scale = dpi / 96f; } catch { }
            helpRect = CalcHelpRect();
            helpTimer.Start();
            Invalidate();
        }

        float CurrentWidth
        {
            get { return baseWidth * scale * (colorIndex == 3 ? 4f : 1f); } // 형광펜은 굵게
        }

        static Pen MakePen(Stroke s)
        {
            Pen p = new Pen(s.Color, s.Width);
            p.StartCap = LineCap.Round;
            p.EndCap = LineCap.Round;
            p.LineJoin = LineJoin.Round;
            return p;
        }

        static void DrawStroke(Graphics g, Stroke s)
        {
            if (s.Points.Count == 0) return;
            using (Pen p = MakePen(s))
            {
                if (s.Points.Count == 1)
                {
                    using (SolidBrush b = new SolidBrush(s.Color))
                        g.FillEllipse(b, s.Points[0].X - s.Width / 2, s.Points[0].Y - s.Width / 2, s.Width, s.Width);
                }
                else if (s.Straight)
                {
                    g.DrawLine(p, s.Points[0], s.Points[s.Points.Count - 1]);
                }
                else
                {
                    using (GraphicsPath path = new GraphicsPath())
                    {
                        path.AddLines(s.Points.ToArray()); // 한 경로로 그려야 형광펜 겹친 부분이 진해지지 않는다
                        g.DrawPath(p, path);
                    }
                }
            }
        }

        /// committed = 원본 + 모든 완성된 획 (되돌리기/지우기 때 다시 그림)
        void Redraw()
        {
            using (Graphics g = Graphics.FromImage(committed))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.DrawImageUnscaled(shot, 0, 0);
                g.CompositingMode = CompositingMode.SourceOver;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                foreach (Stroke s in strokes) DrawStroke(g, s);
            }
        }

        void Commit(Stroke s)
        {
            using (Graphics g = Graphics.FromImage(committed))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                DrawStroke(g, s);
            }
        }

        static Rectangle Bounds2(Stroke s)
        {
            if (s.Points.Count == 0) return Rectangle.Empty;
            int l = int.MaxValue, t = int.MaxValue, r = int.MinValue, b = int.MinValue;
            foreach (Point p in s.Points) { l = Math.Min(l, p.X); t = Math.Min(t, p.Y); r = Math.Max(r, p.X); b = Math.Max(b, p.Y); }
            int pad = (int)Math.Ceiling(s.Width) + 2;
            return Rectangle.FromLTRB(l - pad, t - pad, r + pad, b + pad);
        }

        Rectangle HelpRect() { return helpRect; }

        Rectangle CalcHelpRect()
        {
            Size sz = TextRenderer.MeasureText(Help, hintFont);
            Screen scr = Screen.FromPoint(Cursor.Position);
            Rectangle sb = scr.Bounds;
            int w = sz.Width + 32, h = sz.Height + 16;
            return new Rectangle(sb.X - vs.X + (sb.Width - w) / 2, sb.Y - vs.Y + 24, w, h);
        }

        Rectangle ToastRect()
        {
            if (toast == null) return Rectangle.Empty;
            Size sz = TextRenderer.MeasureText(toast, hintFont);
            return new Rectangle(toastAt.X + 18, toastAt.Y + 18, sz.Width + 16, sz.Height + 8);
        }

        void InvalidateToast() { Rectangle r = ToastRect(); if (!r.IsEmpty) Invalidate(r); }

        void ShowToast(string text)
        {
            InvalidateToast();
            toast = text;
            toastAt = PointToClient(Cursor.Position);
            InvalidateToast();
            toastTimer.Stop();
            toastTimer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle clip = e.ClipRectangle;
            g.DrawImage(committed, clip, clip, GraphicsUnit.Pixel);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (current != null) DrawStroke(g, current);

            if (showHelp) DrawLabel(g, HelpRect(), Help);
            if (toast != null) DrawLabel(g, ToastRect(), toast);

            // 화면 테두리: 지금 펜 모드라는 표시
            using (Pen border = new Pen(Color.FromArgb(200, 235, 30, 30), 3f * scale))
                g.DrawRectangle(border, 1, 1, ClientSize.Width - 3, ClientSize.Height - 3);
        }

        void DrawLabel(Graphics g, Rectangle r, string text)
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(210, 20, 20, 20)))
                g.FillRectangle(b, r);
            TextRenderer.DrawText(g, text, hintFont, r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right) { Close(); return; }
            if (e.Button != MouseButtons.Left) return;
            if (showHelp) { showHelp = false; Invalidate(HelpRect()); }
            current = new Stroke { Color = Palette[colorIndex], Width = CurrentWidth, Straight = (ModifierKeys & Keys.Shift) != 0 };
            current.Points.Add(e.Location);
            Invalidate(Bounds2(current));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (current == null) return;
            Rectangle before = Bounds2(current);
            if (current.Straight)
            {
                if (current.Points.Count > 1) current.Points[1] = e.Location; else current.Points.Add(e.Location);
            }
            else
            {
                Point last = current.Points[current.Points.Count - 1];
                if (last == e.Location) return;
                current.Points.Add(e.Location);
            }
            Invalidate(Rectangle.Union(before, Bounds2(current)));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || current == null) return;
            strokes.Add(current);
            Commit(current);
            Invalidate(Bounds2(current));
            current = null;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            baseWidth = Math.Max(1f, Math.Min(40f, baseWidth + (e.Delta > 0 ? 1f : -1f)));
            ShowToast("굵기 " + baseWidth);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) { Close(); return; }
            if (e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D5) { SetColor(e.KeyCode - Keys.D1); return; }
            if (e.KeyCode >= Keys.NumPad1 && e.KeyCode <= Keys.NumPad5) { SetColor(e.KeyCode - Keys.NumPad1); return; }
            if (e.Control && e.KeyCode == Keys.Z) { Undo(); return; }
            if (e.KeyCode == Keys.E || e.KeyCode == Keys.Delete) { ClearAll(); return; }
            if (e.KeyCode == Keys.Enter || (e.Control && e.KeyCode == Keys.C)) { RequestRegionCapture(); return; }
            if (e.KeyCode == Keys.F1 || e.KeyCode == Keys.H) { showHelp = !showHelp; Invalidate(HelpRect()); }
            if (e.KeyCode == Keys.Oemplus || e.KeyCode == Keys.Add) { baseWidth = Math.Min(40f, baseWidth + 1); ShowToast("굵기 " + baseWidth); }
            if (e.KeyCode == Keys.OemMinus || e.KeyCode == Keys.Subtract) { baseWidth = Math.Max(1f, baseWidth - 1); ShowToast("굵기 " + baseWidth); }
        }

        void SetColor(int i)
        {
            colorIndex = i;
            ShowToast(PaletteName[i]);
        }

        void Undo()
        {
            if (strokes.Count == 0) return;
            Rectangle r = Bounds2(strokes[strokes.Count - 1]);
            strokes.RemoveAt(strokes.Count - 1);
            Redraw();
            Invalidate(r);
        }

        void ClearAll()
        {
            if (strokes.Count == 0) return;
            strokes.Clear();
            Redraw();
            Invalidate();
        }

        /// 그린 결과 위에서 클릭 → 클릭 영역 캡처로 넘어간다.
        public void RequestRegionCapture()
        {
            if (current != null) { strokes.Add(current); Commit(current); current = null; }
            Bitmap result = new Bitmap(committed.Width, committed.Height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(result)) g.DrawImageUnscaled(committed, 0, 0);
            Action<Bitmap> h = RegionCaptureRequested;
            Hide();
            Close();
            if (h != null) h(result); else result.Dispose();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                toastTimer.Dispose();
                helpTimer.Dispose();
                shot.Dispose();
                committed.Dispose();
                hintFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
