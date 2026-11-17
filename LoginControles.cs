using System.Drawing.Drawing2D;
using System.ComponentModel;

namespace Trabajo_Janier
{
    public class PanelDoble : Panel
    {
        public PanelDoble()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }

    public class CampoRedondeado : PanelDoble
    {
        private static readonly Color Borde = Color.FromArgb(221, 230, 223);
        private static readonly Color BordeFoco = Color.FromArgb(44, 122, 64);
        private static readonly Color Gris = Color.FromArgb(95, 111, 100);

        private readonly Icono icono;
        private readonly bool esPassword;

        public TextBox Caja { get; }

        private Rectangle ZonaOjo => new(Width - 38, (Height - 20) / 2, 20, 20);

        public CampoRedondeado(Icono icono, string placeholder, bool esPassword)
        {
            this.icono = icono;
            this.esPassword = esPassword;

            Caja = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(22, 48, 31),
                Font = new Font("Segoe UI", 10.5F),
                PlaceholderText = placeholder,
                UseSystemPasswordChar = esPassword
            };
            Caja.Enter += (_, _) => Invalidate();
            Caja.Leave += (_, _) => Invalidate();
            Controls.Add(Caja);
        }

                protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            int izquierda = icono == Icono.Ninguno ? 16 : 44;
            int derecha = esPassword ? 46 : 16;
            Caja.SetBounds(izquierda, (Height - Caja.Height) / 2, Math.Max(10, Width - izquierda - derecha), Caja.Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using var ruta = Iconos.Redondeado(new RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F), 14);
            using var fondo = new SolidBrush(Color.White);
            using var pen = new Pen(Caja.Focused ? BordeFoco : Borde);
            g.FillPath(fondo, ruta);
            g.DrawPath(pen, ruta);

            Iconos.Dibujar(g, icono, new RectangleF(15, (Height - 19) / 2F, 19, 19), Gris);
            if (esPassword)
            {
                Iconos.Dibujar(g, Caja.UseSystemPasswordChar ? Icono.Ojo : Icono.OjoTachado, ZonaOjo, Color.FromArgb(148, 163, 152));
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = esPassword && ZonaOjo.Contains(e.Location) ? Cursors.Hand : Cursors.IBeam;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (esPassword && ZonaOjo.Contains(e.Location))
            {
                Caja.UseSystemPasswordChar = !Caja.UseSystemPasswordChar;
                Invalidate();
            }
            Caja.Focus();
        }
    }

    public class BotonRedondeado : Control
    {
        private bool sobre;
[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
public Color ColorFondo { get; init; } = Color.White;

[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
public Color ColorHover { get; init; } = Color.White;

[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
public Color ColorBorde { get; init; } = Color.Empty;

[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
public Color ColorTexto { get; init; } = Color.Black;

[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
public Icono IconoBoton { get; init; } = Icono.Ninguno;

[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
public int Radio { get; init; } = 14;
       

        public BotonRedondeado()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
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

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode is Keys.Enter or Keys.Space)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var color = sobre && Enabled ? ColorHover : ColorFondo;
            if (!Enabled)
            {
                color = ControlPaint.Light(color, 0.35F);
            }

            using var ruta = Iconos.Redondeado(new RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F), Radio);
            using var fondo = new SolidBrush(color);
            g.FillPath(fondo, ruta);

            if (!ColorBorde.IsEmpty)
            {
                using var pen = new Pen(ColorBorde);
                g.DrawPath(pen, ruta);
            }

            var medida = TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.NoPadding);
            int anchoIcono = IconoBoton == Icono.Ninguno ? 0 : 26;
            int x = (Width - anchoIcono - medida.Width) / 2;

            if (anchoIcono > 0)
            {
                Iconos.Dibujar(g, IconoBoton, new RectangleF(x, (Height - 18) / 2F, 18, 18), ColorTexto);
            }

            TextRenderer.DrawText(g, Text, Font, new Rectangle(x + anchoIcono, 0, medida.Width + 4, Height), ColorTexto, color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}