using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace WebHamRadioLink
{
    /// <summary>Fenêtre annexe de HamRadioLink (ampli, journal, etc.) : image reçue, souris renvoyée au serveur avec l'identifiant de la fenêtre.</summary>
    class WinForm : Form
    {
        public readonly string Id; readonly Link lnk; readonly Surface sf; bool busy;
        public Func<bool> IsLocked;
        public WinForm(string id, string title, Link l)
        {
            Id = id; lnk = l; Text = title + " — HamRadioLink"; BackColor = Color.FromArgb(12, 15, 21); ShowInTaskbar = true;
            StartPosition = FormStartPosition.Manual; ClientSize = new Size(640, 400); MinimumSize = new Size(200, 120);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            sf = new Surface(this); sf.Dock = DockStyle.Fill; Controls.Add(sf);
            FormClosing += delegate(object s, FormClosingEventArgs e) { if (e.CloseReason == CloseReason.UserClosing && lnk.Connected) lnk.WinOpen(Id, false); };
        }
        public void SetFrame(byte[] jpg)
        {
            if (busy) return; busy = true;
            try
            {
                Bitmap bmp; using (MemoryStream ms = new MemoryStream(jpg)) using (Bitmap t = new Bitmap(ms)) bmp = new Bitmap(t);
                BeginInvoke(new Action(delegate
                {
                    bool first = sf.Img == null; Image old = sf.Img; sf.Img = bmp;
                    if (first) { int w = Math.Min(bmp.Width, Screen.FromControl(this).WorkingArea.Width - 60), h = bmp.Height * w / bmp.Width; ClientSize = new Size(w, Math.Min(h, Screen.FromControl(this).WorkingArea.Height - 80)); }
                    sf.Invalidate(); busy = false; if (old != null) old.Dispose();
                }));
            }
            catch { busy = false; }
        }
        class Surface : Control
        {
            public Image Img; readonly WinForm o; RectangleF dst; bool down; int lastMove;
            public Surface(WinForm f) { o = f; SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true); BackColor = Color.FromArgb(12, 15, 21); }
            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(BackColor); Image im = Img; if (im == null) { dst = RectangleF.Empty; return; }
                float s = Math.Min(Width / (float)im.Width, Height / (float)im.Height), w = im.Width * s, h = im.Height * s;
                dst = new RectangleF((Width - w) / 2f, (Height - h) / 2f, w, h);
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBilinear; e.Graphics.DrawImage(im, dst);
            }
            protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }
            bool Norm(Point p, out float nx, out float ny)
            {
                nx = ny = 0; if (dst.Width < 1) return false; nx = (p.X - dst.Left) / dst.Width; ny = (p.Y - dst.Top) / dst.Height;
                bool inside = nx >= 0 && nx <= 1 && ny >= 0 && ny <= 1; nx = Math.Max(0f, Math.Min(1f, nx)); ny = Math.Max(0f, Math.Min(1f, ny)); return inside;
            }
            bool Lock { get { return o.IsLocked != null && o.IsLocked(); } }
            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Focus(); }
            protected override void OnMouseDown(MouseEventArgs e)
            { base.OnMouseDown(e); if (Lock || e.Button != MouseButtons.Left) return; float x, y; if (Norm(e.Location, out x, out y)) { down = true; Capture = true; o.lnk.WinTouch(o.Id, 0, x, y, 0); } }
            protected override void OnMouseMove(MouseEventArgs e)
            { base.OnMouseMove(e); if (!down || Lock) return; int n = Environment.TickCount; if (n - lastMove < 25) return; lastMove = n; float x, y; Norm(e.Location, out x, out y); o.lnk.WinTouch(o.Id, 1, x, y, 0); }
            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e); if (Lock) return; float x, y; bool inside = Norm(e.Location, out x, out y);
                if (e.Button == MouseButtons.Left && down) { down = false; Capture = false; o.lnk.WinTouch(o.Id, 2, x, y, 0); }
                else if (e.Button == MouseButtons.Right && inside) o.lnk.WinTouch(o.Id, 3, x, y, 0);
            }
            protected override void OnMouseWheel(MouseEventArgs e)
            { base.OnMouseWheel(e); if (Lock) return; float x, y; if (Norm(e.Location, out x, out y)) o.lnk.WinTouch(o.Id, 4, x, y, e.Delta > 0 ? 120 : -120); }
        }
    }
}
