using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Trabajo_Janier
{
    public class BotonCampana : Control
    {
        private static readonly Color FondoHover = Color.FromArgb(232, 240, 230);
        private static readonly Color ColorIcono = Color.FromArgb(75, 85, 80);
        private static readonly Color Rojo = Color.FromArgb(220, 38, 38);

        private int conteo;
        private bool sobre;

        public BotonCampana()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Size = new Size(44, 44);
            Cursor = Cursors.Hand;
            BackColor = Color.White;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Conteo
        {
            get => conteo;
            set
            {
                conteo = Math.Max(0, value);
                Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            sobre = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            sobre = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            if (sobre)
            {
                using var ruta = Iconos.Redondeado(new RectangleF(2, 4, Width - 6, Height - 6), 10);
                using var fondo = new SolidBrush(FondoHover);
                g.FillPath(fondo, ruta);
            }

            Iconos.Dibujar(g, Icono.Campana, new RectangleF(10, 13, 20, 20), ColorIcono, 1.8F);

            if (conteo <= 0)
            {
                return;
            }

            string texto = conteo > 99 ? "99+" : conteo.ToString();
            using var fuente = new Font("Segoe UI", 7.5F, FontStyle.Bold);
            var medida = TextRenderer.MeasureText(g, texto, fuente, Size.Empty, TextFormatFlags.NoPadding);
            float ancho = Math.Max(18F, medida.Width + 8F);
            var zona = new RectangleF(Width - ancho - 2, 1, ancho, 18);

            using (var ruta = Iconos.Redondeado(zona, 9))
            using (var fondo = new SolidBrush(Rojo))
            using (var borde = new Pen(BackColor, 2F))
            {
                g.FillPath(fondo, ruta);
                g.DrawPath(borde, ruta);
            }

            TextRenderer.DrawText(g, texto, fuente, Rectangle.Round(zona), Color.White, Rojo,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    public class ChipUsuario : Control
    {
        private static readonly Color FondoHover = Color.FromArgb(232, 240, 230);
        private static readonly Color FondoAvatar = Color.FromArgb(229, 238, 231);
        private static readonly Color Verde = Color.FromArgb(46, 125, 50);
        private static readonly Color Texto = Color.FromArgb(28, 40, 38);
        private static readonly Color Gris = Color.FromArgb(107, 114, 128);
        private static readonly Font FuenteNombre = new("Segoe UI", 11F, FontStyle.Bold);
        private static readonly Font FuenteRol = new("Segoe UI Semibold", 9F);
        private static readonly Font FuenteInicial = new("Segoe UI", 12F, FontStyle.Bold);
        private const TextFormatFlags Izquierda = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

        private string nombre = string.Empty;
        private string rol = string.Empty;
        private bool sobre;

        public ChipUsuario()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Size = new Size(180, 50);
            Cursor = Cursors.Hand;
            BackColor = Color.White;
        }

        public void Establecer(string nombreUsuario, string rolUsuario)
        {
            nombre = nombreUsuario;
            rol = rolUsuario;
            int anchoNombre = TextRenderer.MeasureText(nombre, FuenteNombre, Size.Empty, TextFormatFlags.NoPadding).Width;
            int anchoRol = TextRenderer.MeasureText(rol, FuenteRol, Size.Empty, TextFormatFlags.NoPadding).Width;
            Width = Math.Min(320, 60 + Math.Max(anchoNombre, anchoRol) + 18);
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            sobre = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            sobre = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            var fondo = sobre ? FondoHover : BackColor;
            if (sobre)
            {
                using var ruta = Iconos.Redondeado(new RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F), (Height - 1) / 2F);
                using var brocha = new SolidBrush(FondoHover);
                g.FillPath(brocha, ruta);
            }

            var avatar = new Rectangle(6, (Height - 38) / 2, 38, 38);
            using (var brocha = new SolidBrush(FondoAvatar))
            {
                g.FillEllipse(brocha, avatar);
            }

            string inicial = nombre.Trim().Length > 0 ? nombre.Trim()[..1].ToUpperInvariant() : "?";
            TextRenderer.DrawText(g, inicial, FuenteInicial, avatar, Verde, FondoAvatar,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            int x = avatar.Right + 12;
            int ancho = Width - x - 12;
            if (string.IsNullOrEmpty(rol))
            {
                TextRenderer.DrawText(g, nombre, FuenteNombre, new Rectangle(x, 0, ancho, Height), Texto, fondo, Izquierda);
                return;
            }

            TextRenderer.DrawText(g, nombre, FuenteNombre, new Rectangle(x, 2, ancho, 28), Texto, fondo, Izquierda);
            TextRenderer.DrawText(g, rol, FuenteRol, new Rectangle(x, 28, ancho, 18), Gris, fondo, Izquierda);
        }
    }
}