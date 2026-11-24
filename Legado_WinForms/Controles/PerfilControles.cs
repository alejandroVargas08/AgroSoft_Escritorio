using System.Drawing.Drawing2D;

namespace Trabajo_Janier
{
    public class TarjetaBlanca : PanelDoble
    {
        public TarjetaBlanca()
        {
            BackColor = Color.FromArgb(247, 249, 246);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var ruta = Iconos.Redondeado(new RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F), 16))
            using (var fondo = new SolidBrush(Color.White))
            using (var borde = new Pen(Color.FromArgb(221, 230, 223)))
            {
                g.FillPath(fondo, ruta);
                g.DrawPath(borde, ruta);
            }
            base.OnPaint(e);
        }
    }

    public class TarjetaAccesoBiometrico : PanelDoble
    {
        private static readonly Color Verde = Color.FromArgb(44, 122, 64);
        private static readonly Color Texto = Color.FromArgb(22, 48, 31);
        private static readonly Color Gris = Color.FromArgb(95, 111, 100);
        private static readonly Color Borde = Color.FromArgb(221, 230, 223);
        private static readonly Color Rojo = Color.FromArgb(185, 28, 28);

        private readonly Icono icono;
        private readonly string titulo;
        private readonly bool disponible;
        private bool configurado;
        private DateTime? fecha;
        private bool sobreBoton;
        private bool sobreEliminar;

        public event EventHandler? CambiarClick;
        public event EventHandler? EliminarClick;

        public TarjetaAccesoBiometrico(Icono icono, string titulo, bool disponible)
        {
            this.icono = icono;
            this.titulo = titulo;
            this.disponible = disponible;
            BackColor = Color.White;
        }

        public void Actualizar(bool estaConfigurado, DateTime? fechaActualizacion)
        {
            configurado = estaConfigurado;
            fecha = fechaActualizacion;
            Invalidate();
        }

        private Rectangle ZonaBoton => new(12, 100, Width - 24, 32);
        private Rectangle ZonaEliminar => new((Width - 70) / 2, 138, 70, 20);

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            const TextFormatFlags centrado = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;

            using (var ruta = Iconos.Redondeado(new RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F), 12))
            using (var fondo = new SolidBrush(Color.White))
            using (var borde = new Pen(configurado ? Verde : Borde))
            {
                g.FillPath(fondo, ruta);
                g.DrawPath(borde, ruta);
            }

            var colorIcono = disponible ? Texto : Gris;
            if (configurado)
            {
                Iconos.Dibujar(g, icono, new RectangleF(Width / 2F - 20, 14, 18, 18), colorIcono);
                Iconos.Dibujar(g, Icono.Verificado, new RectangleF(Width / 2F + 4, 15, 16, 16), Verde, 1.8F);
            }
            else
            {
                Iconos.Dibujar(g, icono, new RectangleF((Width - 18) / 2F, 14, 18, 18), colorIcono);
            }

            using var fuenteTitulo = new Font("Segoe UI Semibold", 10F);
            using var fuenteEstado = new Font("Segoe UI", 8.5F);
            using var fuenteFecha = new Font("Segoe UI", 7.5F);
            using var fuenteBoton = new Font("Segoe UI Semibold", 9F);

            TextRenderer.DrawText(g, titulo, fuenteTitulo, new Rectangle(0, 36, Width, 20), Texto, Color.White, centrado);

            string estado = !disponible ? "Próximamente" : configurado ? "Configurado" : "No configurado";
            TextRenderer.DrawText(g, estado, fuenteEstado, new Rectangle(0, 56, Width, 18), configurado ? Verde : Gris, Color.White, centrado);

            if (configurado && fecha.HasValue)
            {
                TextRenderer.DrawText(g, $"Actualizado el {fecha.Value:dd/MM/yyyy}", fuenteFecha,
                    new Rectangle(0, 74, Width, 16), Gris, Color.White, centrado);
            }

            if (!disponible)
            {
                return;
            }

            var zona = ZonaBoton;
            var fondoBoton = sobreBoton && Enabled ? Color.FromArgb(235, 245, 238) : Color.White;
            using (var rutaBoton = Iconos.Redondeado(new RectangleF(zona.X + 0.5F, zona.Y + 0.5F, zona.Width - 1, zona.Height - 1), 9))
            using (var brocha = new SolidBrush(fondoBoton))
            using (var borde = new Pen(Borde))
            {
                g.FillPath(brocha, rutaBoton);
                g.DrawPath(borde, rutaBoton);
            }
            TextRenderer.DrawText(g, configurado ? "Cambiar" : "+ Agregar", fuenteBoton, zona, Texto, fondoBoton, centrado);

            if (configurado)
            {
                using var fuenteEliminar = new Font("Segoe UI Semibold", 8.5F, sobreEliminar ? FontStyle.Underline : FontStyle.Regular);
                TextRenderer.DrawText(g, "Eliminar", fuenteEliminar, ZonaEliminar, Rojo, Color.White, centrado);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool enBoton = disponible && ZonaBoton.Contains(e.Location);
            bool enEliminar = disponible && configurado && ZonaEliminar.Contains(e.Location);
            Cursor = (enBoton || enEliminar) && Enabled ? Cursors.Hand : Cursors.Default;
            if (enBoton != sobreBoton || enEliminar != sobreEliminar)
            {
                sobreBoton = enBoton;
                sobreEliminar = enEliminar;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            sobreBoton = false;
            sobreEliminar = false;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (!disponible || !Enabled || e.Button != MouseButtons.Left)
            {
                return;
            }

            if (ZonaBoton.Contains(e.Location))
            {
                CambiarClick?.Invoke(this, EventArgs.Empty);
            }
            else if (configurado && ZonaEliminar.Contains(e.Location))
            {
                EliminarClick?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}