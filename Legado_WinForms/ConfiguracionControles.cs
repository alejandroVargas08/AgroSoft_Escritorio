using System.Drawing.Drawing2D;
using System.ComponentModel;


namespace Trabajo_Janier
{
    public class InterruptorConfiguracion : Control
    {
        private static readonly Color Verde = Color.FromArgb(44, 122, 64);
        private static readonly Color Apagado = Color.FromArgb(229, 236, 231);
        private static readonly Color Borde = Color.FromArgb(221, 230, 223);
        private bool activo;

        public event EventHandler? CambioPorUsuario;

        public InterruptorConfiguracion()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Size = new Size(52, 28);
            Cursor = Cursors.Hand;
            BackColor = Color.White;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Activo
        {
            get => activo;
            set
            {
                activo = value;
                Invalidate();
            }
        }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left || !Enabled)
            {
                return;
            }
            Activo = !Activo;
            CambioPorUsuario?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            var pista = new RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F);
            using (var ruta = Iconos.Redondeado(pista, pista.Height / 2))
            using (var fondo = new SolidBrush(activo ? Verde : Apagado))
            using (var borde = new Pen(Borde))
            {
                g.FillPath(fondo, ruta);
                if (!activo)
                {
                    g.DrawPath(borde, ruta);
                }
            }

            float d = Height - 7;
            float x = activo ? Width - d - 4 : 3;
            g.FillEllipse(Brushes.White, x, 3, d, d);

            if (!Enabled)
            {
                using var velo = new SolidBrush(Color.FromArgb(130, BackColor));
                g.FillRectangle(velo, ClientRectangle);
            }
        }
    }

    public class FilaEnlaceConfiguracion : PanelDoble
    {
        private const TextFormatFlags Izquierda = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
        private static readonly Color Gris = Color.FromArgb(95, 111, 100);

        private readonly Icono icono;
        private readonly string texto;
        private readonly Color colorTexto;
        private readonly Color colorHover;
        private readonly bool flecha;
        private bool sobre;

        public FilaEnlaceConfiguracion(Icono icono, string texto, Color colorTexto, Color colorHover, bool flecha)
        {
            this.icono = icono;
            this.texto = texto;
            this.colorTexto = colorTexto;
            this.colorHover = colorHover;
            this.flecha = flecha;
            BackColor = Color.White;
            Cursor = Cursors.Hand;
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
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var fondo = sobre ? colorHover : Color.White;

            if (sobre)
            {
                using var ruta = Iconos.Redondeado(new RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F), 10);
                using var brocha = new SolidBrush(colorHover);
                g.FillPath(brocha, ruta);
            }

            var colorIcono = flecha ? Gris : colorTexto;
            Iconos.Dibujar(g, icono, new RectangleF(12, (Height - 18) / 2F, 18, 18), colorIcono, 1.8F);

            using var fuente = new Font(flecha ? "Segoe UI Semibold" : "Segoe UI", 11F);
            TextRenderer.DrawText(g, texto, fuente, new Rectangle(44, 0, Width - 84, Height), colorTexto, fondo, Izquierda);

            if (flecha)
            {
                Iconos.Dibujar(g, Icono.ChevronDerecha, new RectangleF(Width - 30, (Height - 16) / 2F, 16, 16), Gris, 1.8F);
            }
        }
    }

    public class TarjetaTexto : TarjetaBlanca
    {
        private const int Margen = 22;
        private const TextFormatFlags Parrafo = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;
        private static readonly Color Texto = Color.FromArgb(22, 48, 31);
        private static readonly Color Gris = Color.FromArgb(95, 111, 100);
        private static readonly Font FuenteTitulo = new("Segoe UI", 12F, FontStyle.Bold);
        private static readonly Font FuenteSubtitulo = new("Segoe UI", 10F);
        private static readonly Font FuenteCuerpo = new("Segoe UI", 10.5F);

        private readonly string titulo;
        private readonly string cuerpo;
        private readonly string? subtitulo;

        public TarjetaTexto(string titulo, string cuerpo, string? subtitulo = null)
        {
            this.titulo = titulo;
            this.cuerpo = cuerpo;
            this.subtitulo = subtitulo;
        }

        private (string Texto, Font Fuente, Color Color, int Espacio)[] Bloques() =>
            subtitulo == null
                ? new[] { (titulo, FuenteTitulo, Texto, 10), (cuerpo, FuenteCuerpo, Gris, 0) }
                : new[] { (titulo, FuenteTitulo, Texto, 6), (subtitulo, FuenteSubtitulo, Gris, 14), (cuerpo, FuenteCuerpo, Gris, 0) };

        public void Ajustar(int ancho)
        {
            int interior = ancho - Margen * 2;
            int alto = 20;
            foreach (var bloque in Bloques())
            {
                alto += Medir(bloque.Texto, bloque.Fuente, interior) + bloque.Espacio;
            }
            Size = new Size(ancho, alto + 20);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            int interior = Width - Margen * 2;
            int y = 20;
            foreach (var bloque in Bloques())
            {
                int alto = Medir(bloque.Texto, bloque.Fuente, interior);
                TextRenderer.DrawText(e.Graphics, bloque.Texto, bloque.Fuente, new Rectangle(Margen, y, interior, alto), bloque.Color, Color.White, Parrafo);
                y += alto + bloque.Espacio;
            }
        }

        private static int Medir(string texto, Font fuente, int ancho) =>
            TextRenderer.MeasureText(texto, fuente, new Size(ancho, int.MaxValue), Parrafo).Height;
    }
}