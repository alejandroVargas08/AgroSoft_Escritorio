using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Trabajo_Janier
{
    public class EtiquetaCampo : Control
    {
        private readonly bool requerido;

        public EtiquetaCampo(string texto, bool requerido)
        {
            this.requerido = requerido;
            Text = texto;
            TabStop = false;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Color.FromArgb(247, 249, 246);
            Font = new Font("Segoe UI Semibold", 10F);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
            var medida = TextRenderer.MeasureText(e.Graphics, Text, Font, Size.Empty, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 0, medida.Width + 2, Height),
                Color.FromArgb(22, 48, 31), BackColor, flags);

            if (requerido)
            {
                TextRenderer.DrawText(e.Graphics, "*", Font, new Rectangle(medida.Width + 5, 0, 12, Height),
                    Color.FromArgb(220, 38, 38), BackColor, flags);
            }
        }
    }

    public class ComboRedondeado : PanelDoble
    {
        public ComboBox Combo { get; }

        public ComboRedondeado()
        {
            Combo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(22, 48, 31),
                Font = new Font("Segoe UI", 10.5F),
                MaxDropDownItems = 10
            };
            Combo.GotFocus += (_, _) => Invalidate();
            Combo.LostFocus += (_, _) => Invalidate();
            Combo.DropDown += (_, _) => AjustarLista();
            Controls.Add(Combo);
        }

        private void AjustarLista()
        {
            int ancho = Combo.Width;
            foreach (var item in Combo.Items)
            {
                ancho = Math.Max(ancho, TextRenderer.MeasureText(item?.ToString() ?? string.Empty, Combo.Font).Width + 30);
            }
            Combo.DropDownWidth = Math.Min(ancho, 640);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Combo.SetBounds(12, (Height - Combo.Height) / 2, Math.Max(10, Width - 24), Combo.Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var ruta = Iconos.Redondeado(new RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F), 14);
            using var fondo = new SolidBrush(Color.White);
            using var pen = new Pen(Combo.Focused ? Color.FromArgb(44, 122, 64) : Color.FromArgb(221, 230, 223));
            g.FillPath(fondo, ruta);
            g.DrawPath(pen, ruta);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Combo.Focus();
            Combo.DroppedDown = true;
        }
    }

    public class TarjetaBiometrica : PanelDoble
    {
        private static readonly Color Verde = Color.FromArgb(44, 122, 64);
        private static readonly Color Texto = Color.FromArgb(22, 48, 31);
        private static readonly Color Gris = Color.FromArgb(95, 111, 100);
        private static readonly Color Borde = Color.FromArgb(221, 230, 223);

        private readonly Icono icono;
        private readonly string titulo;
        private bool agregado;
        private bool sobreBoton;

        public event EventHandler? AgregarClick;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Agregado
        {
            get => agregado;
            set
            {
                agregado = value;
                Invalidate();
            }
        }

        private Rectangle ZonaBoton => new((Width - 80) / 2, 68, 80, 24);

        public TarjetaBiometrica(Icono icono, string titulo)
        {
            this.icono = icono;
            this.titulo = titulo;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var colorFondo = agregado ? Color.FromArgb(240, 248, 242) : Color.White;
            const TextFormatFlags centrado = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;

            using (var ruta = Iconos.Redondeado(new RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F), 12))
            using (var fondo = new SolidBrush(colorFondo))
            using (var borde = new Pen(agregado ? Verde : Borde))
            {
                g.FillPath(fondo, ruta);
                g.DrawPath(borde, ruta);
            }

            Iconos.Dibujar(g, icono, new RectangleF((Width - 18) / 2F, 10, 18, 18), Texto);

            using var fuenteTitulo = new Font("Segoe UI Semibold", 9.5F);
            using var fuenteEstado = new Font("Segoe UI", 8F);
            using var fuenteBoton = new Font("Segoe UI Semibold", 8F);
            TextRenderer.DrawText(g, titulo, fuenteTitulo, new Rectangle(0, 30, Width, 20), Texto, colorFondo, centrado);
            TextRenderer.DrawText(g, agregado ? "Agregado ✓" : "No agregado", fuenteEstado,
                new Rectangle(0, 48, Width, 16), agregado ? Verde : Gris, colorFondo, centrado);

            var zona = ZonaBoton;
            var fondoBoton = sobreBoton ? Color.FromArgb(235, 245, 238) : Color.White;
            using (var rutaBoton = Iconos.Redondeado(new RectangleF(zona.X + 0.5F, zona.Y + 0.5F, zona.Width - 1, zona.Height - 1), 8))
            using (var brochaBoton = new SolidBrush(fondoBoton))
            using (var bordeBoton = new Pen(Borde))
            {
                g.FillPath(brochaBoton, rutaBoton);
                g.DrawPath(bordeBoton, rutaBoton);
            }

            TextRenderer.DrawText(g, agregado ? "Repetir" : "+ Agregar", fuenteBoton, zona, Texto, fondoBoton, centrado);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool dentro = ZonaBoton.Contains(e.Location);
            Cursor = dentro ? Cursors.Hand : Cursors.Default;
            if (dentro != sobreBoton)
            {
                sobreBoton = dentro;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            sobreBoton = false;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left && ZonaBoton.Contains(e.Location))
            {
                AgregarClick?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}