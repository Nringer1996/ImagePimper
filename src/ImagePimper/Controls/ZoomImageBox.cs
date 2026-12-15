using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ImagePimper.Controls
{
    /// <summary>Image control with zoom (mouse wheel), fit-to-window and panning (drag). Transparent areas show a checkerboard.</summary>
    public sealed class ZoomImageBox : Control
    {
        private Image _image;
        private float _zoom = 1f;
        private bool _fit = true;
        private PointF _offset;
        private Point _dragStart;
        private PointF _offsetStart;
        private bool _dragging;

        public event EventHandler ZoomChanged;

        public ZoomImageBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
            BackColor = Color.FromArgb(45, 45, 48);
        }

        public Image Image
        {
            get => _image;
            set { _image = value; _fit = true; Invalidate(); ZoomChanged?.Invoke(this, EventArgs.Empty); }
        }

        public float Zoom => _fit ? FitZoom : _zoom;

        private float FitZoom
        {
            get
            {
                if (_image == null || Width <= 0 || Height <= 0) return 1f;
                return Math.Min(1f, Math.Min((Width - 8f) / _image.Width, (Height - 8f) / _image.Height));
            }
        }

        public void FitToWindow() { _fit = true; Invalidate(); ZoomChanged?.Invoke(this, EventArgs.Empty); }

        public void SetZoom(float zoom, Point? anchor = null)
        {
            if (_image == null) return;
            float old = Zoom;
            zoom = Math.Max(0.02f, Math.Min(32f, zoom));
            var a = anchor ?? new Point(Width / 2, Height / 2);
            var origin = ImageOrigin(old);
            float ix = (a.X - origin.X) / old, iy = (a.Y - origin.Y) / old;
            _fit = false;
            _zoom = zoom;
            var centered = ImageOrigin(zoom, false);
            _offset = new PointF(a.X - ix * zoom - centered.X, a.Y - iy * zoom - centered.Y);
            Invalidate();
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }

        private PointF ImageOrigin(float zoom, bool withOffset = true)
        {
            float w = _image.Width * zoom, h = _image.Height * zoom;
            float x = (Width - w) / 2f, y = (Height - h) / 2f;
            if (withOffset && !_fit) { x += _offset.X; y += _offset.Y; }
            return new PointF(x, y);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            SetZoom(Zoom * (e.Delta > 0 ? 1.25f : 0.8f), e.Location);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button == MouseButtons.Left && !_fit) { _dragging = true; _dragStart = e.Location; _offsetStart = _offset; Cursor = Cursors.SizeAll; }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                _offset = new PointF(_offsetStart.X + e.X - _dragStart.X, _offsetStart.Y + e.Y - _dragStart.Y);
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
            Cursor = Cursors.Default;
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            base.OnDoubleClick(e);
            if (_fit) SetZoom(1f); else FitToWindow();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_image == null) return;
            float z = Zoom;
            var o = ImageOrigin(z);
            var rect = new RectangleF(o.X, o.Y, _image.Width * z, _image.Height * z);

            using (var light = new SolidBrush(Color.FromArgb(204, 204, 204)))
            using (var dark = new SolidBrush(Color.FromArgb(240, 240, 240)))
            {
                var clip = RectangleF.Intersect(rect, ClientRectangle);
                e.Graphics.FillRectangle(dark, clip);
                const int s = 10;
                for (float y = clip.Top; y < clip.Bottom; y += s)
                    for (float x = clip.Left; x < clip.Right; x += s)
                        if ((((int)((x - rect.Left) / s) + (int)((y - rect.Top) / s)) & 1) == 0)
                            e.Graphics.FillRectangle(light, x, y, Math.Min(s, clip.Right - x), Math.Min(s, clip.Bottom - y));
            }
            e.Graphics.InterpolationMode = z >= 2 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            e.Graphics.DrawImage(_image, rect);
        }
    }
}
