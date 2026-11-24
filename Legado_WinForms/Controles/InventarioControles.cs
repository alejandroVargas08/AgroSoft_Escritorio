using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;
using static Trabajo_Janier.EstiloInventario;

namespace Trabajo_Janier
{
    internal static class EstiloInventario
    {
        public static readonly Color Fondo = Color.FromArgb(247, 249, 246);
        public static readonly Color Texto = Color.FromArgb(22, 48, 31);
        public static readonly Color Gris = Color.FromArgb(95, 111, 100);
        public static readonly Color Linea = Color.FromArgb(221, 230, 223);
        public static readonly Color Verde = Color.FromArgb(44, 122, 64);
        public static readonly Color VerdeHover = Color.FromArgb(34, 104, 54);
        public static readonly Color VerdeSuave = Color.FromArgb(225, 239, 229);
        public static readonly Color Hover = Color.FromArgb(235, 245, 238);
        public static readonly Color FondoDato = Color.FromArgb(232, 241, 234);
        public static readonly Color Pista = Color.FromArgb(229, 238, 231);
        public static readonly Color Naranja = Color.FromArgb(241, 108, 7);
        public static readonly Color NaranjaSuave = Color.FromArgb(255, 243, 224);
        public static readonly Color VerdeEntrada = Color.FromArgb(5, 150, 105);
        public static readonly Color VerdeEntradaSuave = Color.FromArgb(209, 250, 229);
        public static readonly Color Rojo = Color.FromArgb(185, 28, 28);
        public static readonly Color RojoSuave = Color.FromArgb(254, 226, 226);
        public static readonly Color BordeRojo = Color.FromArgb(254, 202, 202);
        public static readonly Color Azul = Color.FromArgb(29, 78, 216);
        public static readonly Color AzulSuave = Color.FromArgb(219, 234, 254);

        public static readonly Font FuenteNombre = new("Segoe UI Semibold", 12.5F);
        public static readonly Font FuentePequena = new("Segoe UI", 9F);
        public static readonly Font FuenteDatoEtiqueta = new("Segoe UI", 8.5F);
        public static readonly Font FuenteDatoValor = new("Segoe UI", 9F, FontStyle.Bold);
        public static readonly Font FuenteMonto = new("Segoe UI", 12.5F, FontStyle.Bold);
        public static readonly Font FuenteBadge = new("Segoe UI Semibold", 8.5F);
        public static readonly Font FuentePestana = new("Segoe UI Semibold", 10F);

        public const TextFormatFlags Izquierda = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
        public const TextFormatFlags Derecha = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
        public const TextFormatFlags Centro = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

        private static readonly CultureInfo Colombia = new("es-CO");

        public static string Numero(decimal valor) => valor.ToString("#,##0.##", Colombia);

        public static string Moneda(decimal valor) => "$ " + valor.ToString("#,##0", Colombia);

        public static string Fecha(DateTime? fecha) =>
            fecha.HasValue
                ? fecha.Value.ToLocalTime().ToString("d 'de' MMM 'de' yyyy", Colombia).Replace(".", string.Empty)
                : "Sin fecha";

        public static void Rellenar(Graphics g, Rectangle area, Color color, float radio)
        {
            if (area.Width <= 0 || area.Height <= 0)
            {
                return;
            }

            using var brocha = new SolidBrush(color);
            radio = Math.Min(radio, Math.Min(area.Width, area.Height) / 2F);
            if (radio < 1)
            {
                g.FillRectangle(brocha, area);
                return;
            }

            using var ruta = Iconos.Redondeado(area, radio);
            g.FillPath(brocha, ruta);
        }

        public static void DibujarTarjeta(Graphics g, Size tamano, Color borde)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Fondo);
            using var ruta = Iconos.Redondeado(new RectangleF(0.5F, 0.5F, tamano.Width - 1.5F, tamano.Height - 1.5F), 14);
            using var relleno = new SolidBrush(Color.White);
            using var pen = new Pen(borde);
            g.FillPath(relleno, ruta);
            g.DrawPath(pen, ruta);
        }

        public static void DibujarCajaIcono(Graphics g, Rectangle area, Color fondo, Icono icono, Color color)
        {
            Rellenar(g, area, fondo, 8);
            int lado = area.Width / 2 + 2;
            Iconos.Dibujar(g, icono, new RectangleF(area.X + (area.Width - lado) / 2F, area.Y + (area.Height - lado) / 2F, lado, lado), color, 2F);
        }

        public static void DibujarDato(Graphics g, Rectangle area, string etiqueta, string valor)
        {
            Rellenar(g, area, FondoDato, 8);
            TextRenderer.DrawText(g, etiqueta, FuenteDatoEtiqueta, new Rectangle(area.X + 6, area.Y + 6, area.Width - 12, 16), Gris, FondoDato, Centro);
            TextRenderer.DrawText(g, valor, FuenteDatoValor, new Rectangle(area.X + 6, area.Y + 22, area.Width - 12, 18), Texto, FondoDato, Centro);
        }
    }

    public class PestanasInventario : Control
    {
        private readonly string[] titulos;
        private int seleccionada;
        private int sobre = -1;

        public event EventHandler? CambioPestana;

        public PestanasInventario(params string[] titulos)
        {
            this.titulos = titulos;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Height = 36;
            BackColor = Fondo;
            Cursor = Cursors.Hand;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Seleccionada
        {
            get => seleccionada;
            set
            {
                seleccionada = value;
                Invalidate();
            }
        }

        private Rectangle Zona(int indice)
        {
            int ancho = (Width - 8) / titulos.Length;
            return new Rectangle(4 + indice * ancho, 4, ancho, Height - 8);
        }

        private int IndiceEn(Point punto)
        {
            for (int i = 0; i < titulos.Length; i++)
            {
                if (Zona(i).Contains(punto))
                {
                    return i;
                }
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int indice = IndiceEn(e.Location);
            if (indice != sobre)
            {
                sobre = indice;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            sobre = -1;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            int indice = IndiceEn(e.Location);
            if (e.Button != MouseButtons.Left || indice < 0 || indice == seleccionada)
            {
                return;
            }
            Seleccionada = indice;
            CambioPestana?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Rellenar(g, new Rectangle(0, 0, Width - 1, Height - 1), Pista, 10);

            for (int i = 0; i < titulos.Length; i++)
            {
                var zona = Zona(i);
                bool activa = i == seleccionada;
                if (activa)
                {
                    Rellenar(g, zona, Color.White, 8);
                }

                var color = activa ? Verde : i == sobre ? Texto : Gris;
                TextRenderer.DrawText(g, titulos[i], FuentePestana, zona, color, activa ? Color.White : Pista, Centro);
            }
        }
    }

    public class TarjetaInsumo : PanelDoble
    {
        private readonly InsumoInventario insumo;
        private readonly string subtitulo;
        private readonly string? proveedor;

        public TarjetaInsumo(InsumoInventario insumo, string subtitulo, string? proveedor)
        {
            this.insumo = insumo;
            this.subtitulo = subtitulo;
            this.proveedor = string.IsNullOrWhiteSpace(proveedor) ? null : proveedor;
            BackColor = Fondo;
            ResizeRedraw = true;
            Height = CalcularAlto();
        }

        private bool EsHerramienta => insumo.TipoInsumo == "herramienta";
        private bool TieneVidaUtil => EsHerramienta && insumo.VidaUtilHoras is > 0;
        private bool StockBajo => insumo.StockDisponible <= insumo.StockMinimo;

        private int CalcularAlto()
        {
            if (!TieneVidaUtil && proveedor == null)
            {
                return 118;
            }

            int y = 110;
            if (TieneVidaUtil)
            {
                y += 36;
            }
            if (proveedor != null)
            {
                y += 18;
            }
            return y + 12;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            DibujarTarjeta(g, Size, StockBajo ? BordeRojo : Linea);

            DibujarCajaIcono(g, new Rectangle(16, 16, 32, 32),
                EsHerramienta ? NaranjaSuave : VerdeSuave,
                EsHerramienta ? Icono.Llave : Icono.Matraz,
                EsHerramienta ? Naranja : Verde);

            int anchoTexto = Width - 58 - (StockBajo ? 112 : 16);
            TextRenderer.DrawText(g, insumo.Nombre, FuenteNombre, new Rectangle(58, 12, anchoTexto, 24), Texto, Color.White, Izquierda);
            TextRenderer.DrawText(g, subtitulo, FuentePequena, new Rectangle(58, 35, anchoTexto, 16), Gris, Color.White, Izquierda);

            if (StockBajo)
            {
                const string texto = "Stock bajo";
                var medida = TextRenderer.MeasureText(g, texto, FuenteBadge);
                var badge = new Rectangle(Width - 16 - medida.Width - 20, 18, medida.Width + 20, 24);
                Rellenar(g, badge, RojoSuave, 12);
                TextRenderer.DrawText(g, texto, FuenteBadge, badge, Rojo, RojoSuave, Centro);
            }

            int ancho = (Width - 32 - 16) / 3;
            string unidad = insumo.UnidadUso;
            DibujarDato(g, new Rectangle(16, 58, ancho, 44), "Stock actual", $"{Numero(insumo.StockUso)} {unidad}");
            DibujarDato(g, new Rectangle(16 + ancho + 8, 58, ancho, 44), "Stock mínimo", $"{Numero(insumo.StockMinimo)} {unidad}");
            DibujarDato(g, new Rectangle(16 + (ancho + 8) * 2, 58, Width - 32 - (ancho + 8) * 2, 44), "Valor total", Moneda(insumo.ValorInventario));

            int y = 110;
            if (TieneVidaUtil)
            {
                decimal total = insumo.VidaUtilHoras!.Value;
                decimal usadas = insumo.HorasUsadas ?? 0;
                float proporcion = (float)Math.Clamp(usadas / total, 0, 1);

                TextRenderer.DrawText(g, "Vida útil", FuentePequena, new Rectangle(16, y, 200, 16), Gris, Color.White, Izquierda);
                TextRenderer.DrawText(g, $"{Numero(usadas)}h / {Numero(total)}h", FuentePequena, new Rectangle(Width - 216, y, 200, 16), Gris, Color.White, Derecha);

                var pista = new Rectangle(16, y + 20, Width - 32, 6);
                Rellenar(g, pista, Pista, 3);
                Rellenar(g, new Rectangle(pista.X, pista.Y, (int)(pista.Width * proporcion), pista.Height), proporcion >= 0.8F ? Rojo : Naranja, 3);
                y += 36;
            }

            if (proveedor != null)
            {
                TextRenderer.DrawText(g, $"Proveedor: {proveedor}", FuentePequena, new Rectangle(16, y, Width - 32, 18), Gris, Color.White, Izquierda);
            }
        }
    }

    public class TarjetaAlmacen : PanelDoble
    {
        private readonly AlmacenInventario almacen;
        private readonly int items;
        private readonly decimal valor;

        public TarjetaAlmacen(AlmacenInventario almacen, int items, decimal valor)
        {
            this.almacen = almacen;
            this.items = items;
            this.valor = valor;
            BackColor = Fondo;
            ResizeRedraw = true;
            Height = 120;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            DibujarTarjeta(g, Size, Linea);
            DibujarCajaIcono(g, new Rectangle(16, 16, 32, 32), VerdeSuave, Icono.Bodega, Verde);

            TextRenderer.DrawText(g, almacen.Nombre, FuenteNombre, new Rectangle(58, 12, Width - 74, 24), Texto, Color.White, Izquierda);
            if (!string.IsNullOrWhiteSpace(almacen.Ubicacion))
            {
                Iconos.Dibujar(g, Icono.Ubicacion, new RectangleF(58, 38, 11, 11), Gris, 2.2F);
                TextRenderer.DrawText(g, almacen.Ubicacion, FuentePequena, new Rectangle(72, 35, Width - 88, 16), Gris, Color.White, Izquierda);
            }

            int ancho = (Width - 32 - 8) / 2;
            DibujarDato(g, new Rectangle(16, 60, ancho, 44), "Items", items.ToString(CultureInfo.InvariantCulture));
            DibujarDato(g, new Rectangle(16 + ancho + 8, 60, Width - 32 - ancho - 8, 44), "Valor inventario", Moneda(valor));
        }
    }

    public class TarjetaMovimiento : PanelDoble
    {
        private readonly MovimientoInventario movimiento;
        private readonly string insumo;
        private readonly string usuario;
        private readonly string? traslado;

        public TarjetaMovimiento(MovimientoInventario movimiento, string insumo, string usuario, string? traslado)
        {
            this.movimiento = movimiento;
            this.insumo = insumo;
            this.usuario = usuario;
            this.traslado = traslado;
            BackColor = Fondo;
            ResizeRedraw = true;

            int alto = 66;
            if (!string.IsNullOrWhiteSpace(movimiento.Descripcion))
            {
                alto += 16;
            }
            if (traslado != null)
            {
                alto += 16;
            }
            Height = alto;
        }

        private (Color Fondo, Color Color, Icono Icono, string Etiqueta, string Signo) Estilo() => movimiento.Tipo switch
        {
            "entrada" => (VerdeEntradaSuave, VerdeEntrada, Icono.FlechaArriba, "Entrada", "+"),
            "salida" => (RojoSuave, Rojo, Icono.FlechaAbajo, "Salida", "-"),
            "traslado" => (AzulSuave, Azul, Icono.Traslado, "Traslado", string.Empty),
            _ => (NaranjaSuave, Naranja, Icono.Menos, "Ajuste", string.Empty)
        };

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            DibujarTarjeta(g, Size, Linea);
            var estilo = Estilo();

            DibujarCajaIcono(g, new Rectangle(16, (Height - 30) / 2, 30, 30), estilo.Fondo, estilo.Icono, estilo.Color);

            int anchoTexto = Width - 56 - 170;
            TextRenderer.DrawText(g, insumo, FuenteNombre, new Rectangle(56, 12, anchoTexto, 24), Texto, Color.White, Izquierda);
            TextRenderer.DrawText(g, $"{estilo.Etiqueta} · {Fecha(movimiento.Fecha)}", FuentePequena, new Rectangle(56, 36, anchoTexto, 16), Gris, Color.White, Izquierda);

            int y = 52;
            if (!string.IsNullOrWhiteSpace(movimiento.Descripcion))
            {
                TextRenderer.DrawText(g, movimiento.Descripcion, FuentePequena, new Rectangle(56, y, anchoTexto, 16), Gris, Color.White, Izquierda);
                y += 16;
            }
            if (traslado != null)
            {
                TextRenderer.DrawText(g, traslado, FuentePequena, new Rectangle(56, y, anchoTexto, 16), Gris, Color.White, Izquierda);
            }

            var colorMonto = movimiento.Tipo == "entrada" ? VerdeEntrada : movimiento.Tipo == "salida" ? Rojo : Texto;
            TextRenderer.DrawText(g, $"{estilo.Signo}{Numero(movimiento.CantidadUso)}", FuenteMonto, new Rectangle(Width - 176, 12, 160, 24), colorMonto, Color.White, Derecha);
            TextRenderer.DrawText(g, usuario, FuentePequena, new Rectangle(Width - 176, 36, 160, 16), Gris, Color.White, Derecha);
        }
    }
}