using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace ClickCapture
{
    /// 화면 전체를 고정 스크린샷으로 덮고, 클릭1-클릭2(또는 드래그)로 영역을 고르는 창.
    class CaptureOverlay : Form
    {
        public event Action<Bitmap> Captured;

        readonly Bitmap shot;   // 원본
        readonly Bitmap dim;    // 어둡게 처리한 배경
        readonly Rectangle vs;  // 가상 화면(모든 모니터) 영역, 물리 픽셀
        bool anchored;          // 첫 번째 점이 찍혔는가
        bool mouseHeld;         // 첫 클릭 후 버튼을 아직 누르고 있는가(드래그 판별용)
        Point anchor, cur;
        Rectangle[] lastDirty = new Rectangle[0];
        readonly Font labelFont = new Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Pixel);
        readonly Font hintFont = new Font("Malgun Gothic", 15f, FontStyle.Bold, GraphicsUnit.Pixel);
        const string Hint = "클릭 → 클릭 (또는 드래그)으로 영역 선택   ·   Esc / 우클릭: 취소";

        public static Bitmap GrabScreen(out Rectangle bounds)
        {
            bounds = SystemInformation.VirtualScreen;
            Bitmap bmp = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                IntPtr dst = g.GetHdc();
                IntPtr src = Native.GetDC(IntPtr.Zero);
                try { Native.BitBlt(dst, 0, 0, bounds.Width, bounds.Height, src, bounds.X, bounds.Y, Native.SRCCOPY | Native.CAPTUREBLT); }
                finally { Native.ReleaseDC(IntPtr.Zero, src); g.ReleaseHdc(dst); }
            }
            return bmp;
        }

        public CaptureOverlay(Bitmap screenshot, Rectangle virtualScreen)
        {
            shot = screenshot;
            vs = virtualScreen;
            dim = new Bitmap(shot.Width, shot.Height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(dim))
            {
                g.DrawImageUnscaled(shot, 0, 0);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
                    g.FillRectangle(b, 0, 0, dim.Width, dim.Height);
            }

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            Bounds = vs;
            TopMost = true;
            ShowInTaskbar = false;
            KeyPreview = true;
            Cursor = Cursors.Cross;
            BackColor = Color.Black;
            Text = "ClickCapture";
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
            cur = PointToClientSafe(Cursor.Position);
        }

        Point PointToClientSafe(Point screen) { return new Point(screen.X - vs.X, screen.Y - vs.Y); }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // DPI 스케일링 영향 없이 물리 픽셀 기준으로 정확히 덮는다
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, vs.X, vs.Y, vs.Width, vs.Height, Native.SWP_SHOWWINDOW);
            Native.ForceForeground(Handle);
            Activate();
            Invalidate();
        }

        static Rectangle Norm(Point a, Point b)
        {
            return Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X) + 1, Math.Max(a.Y, b.Y) + 1);
        }

        string SizeText(Rectangle r) { return r.Width + " × " + r.Height; }

        Rectangle LabelRect(Rectangle sel, Graphics g)
        {
            Size sz = TextRenderer.MeasureText(SizeText(sel), labelFont);
            int w = sz.Width + 8, h = sz.Height + 4;
            int x = sel.Left, y = sel.Top - h - 4;
            if (y < 0) y = sel.Top + 4;
            if (x + w > ClientSize.Width) x = ClientSize.Width - w;
            return new Rectangle(x, y, w, h);
        }

        Rectangle HintRect()
        {
            Size sz = TextRenderer.MeasureText(Hint, hintFont);
            Screen scr = Screen.FromPoint(new Point(cur.X + vs.X, cur.Y + vs.Y));
            Rectangle sb = scr.Bounds;
            int w = sz.Width + 32, h = sz.Height + 16;
            return new Rectangle(sb.X - vs.X + (sb.Width - w) / 2, sb.Y - vs.Y + 24, w, h);
        }

        Rectangle[] DirtyRegions()
        {
            Rectangle hint = HintRect();
            hint.Inflate(2, 2);
            if (!anchored)
            {
                // 십자선
                return new Rectangle[] {
                    new Rectangle(0, cur.Y - 1, ClientSize.Width, 3),
                    new Rectangle(cur.X - 1, 0, 3, ClientSize.Height),
                    new Rectangle(cur.X + 10, cur.Y + 10, 140, 30),
                    hint };
            }
            Rectangle sel = Norm(anchor, cur);
            Rectangle s2 = sel; s2.Inflate(3, 3);
            Rectangle lbl = new Rectangle(sel.Left - 2, sel.Top - 40, Math.Max(200, sel.Width) + 4, 80);
            if (lbl.Right > ClientSize.Width) lbl.X = ClientSize.Width - 204;
            return new Rectangle[] { s2, lbl, hint };
        }

        void Refresh2()
        {
            foreach (Rectangle r in lastDirty) Invalidate(r);
            lastDirty = DirtyRegions();
            foreach (Rectangle r in lastDirty) Invalidate(r);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle clip = e.ClipRectangle;
            g.DrawImage(dim, clip, clip, GraphicsUnit.Pixel);

            if (anchored)
            {
                Rectangle sel = Norm(anchor, cur);
                Rectangle part = Rectangle.Intersect(sel, clip);
                if (part.Width > 0 && part.Height > 0) g.DrawImage(shot, part, part, GraphicsUnit.Pixel);
                using (Pen p = new Pen(Color.FromArgb(0, 162, 255), 1))
                    g.DrawRectangle(p, sel.X, sel.Y, sel.Width - 1, sel.Height - 1);
                // 모서리 핸들
                using (SolidBrush hb = new SolidBrush(Color.White))
                {
                    foreach (Point c in new Point[] { new Point(sel.Left, sel.Top), new Point(sel.Right - 1, sel.Top), new Point(sel.Left, sel.Bottom - 1), new Point(sel.Right - 1, sel.Bottom - 1) })
                        g.FillRectangle(hb, c.X - 2, c.Y - 2, 5, 5);
                }
                Rectangle lr = LabelRect(sel, g);
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(220, 0, 120, 215)))
                    g.FillRectangle(bg, lr);
                TextRenderer.DrawText(g, SizeText(sel), labelFont, lr, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            else
            {
                using (Pen p = new Pen(Color.FromArgb(180, 0, 162, 255), 1))
                {
                    p.DashStyle = DashStyle.Dash;
                    g.DrawLine(p, 0, cur.Y, ClientSize.Width, cur.Y);
                    g.DrawLine(p, cur.X, 0, cur.X, ClientSize.Height);
                }
                string pos = (cur.X + vs.X) + ", " + (cur.Y + vs.Y);
                TextRenderer.DrawText(g, pos, labelFont, new Point(cur.X + 14, cur.Y + 14), Color.White);
            }

            Rectangle h = HintRect();
            using (GraphicsPath path = RoundRect(h, 10))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(200, 20, 20, 20)))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillPath(b, path);
                g.SmoothingMode = SmoothingMode.None;
            }
            string hint = anchored ? "두 번째 지점을 클릭하세요   ·   우클릭: 다시 선택   ·   Esc: 취소" : Hint;
            TextRenderer.DrawText(g, hint, hintFont, h, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        static GraphicsPath RoundRect(Rectangle r, int rad)
        {
            GraphicsPath p = new GraphicsPath();
            int d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            cur = e.Location;
            Refresh2();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            cur = e.Location;
            if (e.Button == MouseButtons.Right)
            {
                if (anchored) { anchored = false; mouseHeld = false; Invalidate(); }
                else Close();
                return;
            }
            if (e.Button != MouseButtons.Left) return;

            if (!anchored)
            {
                anchored = true;        // 클릭 1
                mouseHeld = true;
                anchor = e.Location;
                Invalidate();
            }
            else
            {
                Finish(e.Location);     // 클릭 2
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !mouseHeld) return;
            mouseHeld = false;
            // 첫 클릭 후 끌어서 놓은 경우 = 드래그 모드로 바로 완료
            if (Math.Abs(e.X - anchor.X) > 6 || Math.Abs(e.Y - anchor.Y) > 6)
                Finish(e.Location);
        }

        void Finish(Point p2)
        {
            Rectangle r = Rectangle.Intersect(Norm(anchor, p2), new Rectangle(Point.Empty, shot.Size));
            if (r.Width < 3 || r.Height < 3) return; // 너무 작으면(더블클릭 등) 무시하고 계속 대기

            Bitmap crop = new Bitmap(r.Width, r.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(crop))
                g.DrawImage(shot, new Rectangle(0, 0, r.Width, r.Height), r, GraphicsUnit.Pixel);

            Hide();
            Action<Bitmap> c = Captured;
            if (c != null) c(crop);
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                shot.Dispose();
                dim.Dispose();
                labelFont.Dispose();
                hintFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
