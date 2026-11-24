using System.ComponentModel;
using System.Drawing.Drawing2D;
using static Trabajo_Janier.EstiloInventario;

namespace Trabajo_Janier
{
    internal static class EstiloNotificaciones
    {
        public static readonly Color FondoSinLeer = Color.FromArgb(236, 243, 237);
        public static readonly Color GrisClaro = Color.FromArgb(150, 160, 152);
        public static readonly Color VerdeRespuesta = Color.FromArgb(21, 128, 61);
        public static readonly Color FondoRespuesta = Color.FromArgb(236, 253, 243);
        public static readonly Color BordeRespuesta = Color.FromArgb(187, 247, 208);

        public static string Hace(DateTime fecha)
        {
            var diferencia = DateTime.Now - fecha;
            if (diferencia.TotalMinutes < 1)
            {
                return "Hace un momento";
            }
            if (diferencia.TotalMinutes < 60)
            {
                return $"Hace {(int)diferencia.TotalMinutes} min";
            }
            if (diferencia.TotalHours < 24)
            {
                return $"Hace {(int)diferencia.TotalHours}h";
            }
            return $"Hace {(int)diferencia.TotalDays}d";
        }

        public static string CategoriaDe(string tipo)
        {
            string t = (tipo ?? string.Empty).ToLowerInvariant();
            if (t.Contains("sensor")) return "sensor";
            if (t.Contains("stock") || t.Contains("insumo")) return "stock";
            if (t.Contains("tarea") || t.Contains("actividad")) return "tarea";
            if (t.Contains("diagnost")) return "diagnostico";
            if (t.Contains("novedad")) return "novedad";
            if (t.Contains("dron") || t.Contains("vuelo")) return "drone";
            return "sistema";
        }

        public static string? DestinoDe(string categoria) => categoria switch
        {
            "sensor" => "Alertas",
            "stock" => "Inventario",
            "tarea" => "MisTareas",
            "diagnostico" => "WikiEpa",
            "novedad" => "#novedades",
            "drone" => "Drones",
            _ => null
        };

        public static (Icono Icono, Color Fondo, Color Color, string Etiqueta) EstiloCategoria(string categoria) => categoria switch
        {
            "sensor" => (Icono.Cpu, RojoSuave, Rojo, "Sensor"),
            "stock" => (Icono.Paquete, NaranjaSuave, Naranja, "Stock"),
            "tarea" => (Icono.Calendario, AzulSuave, Azul, "Tarea"),
            "diagnostico" => (Icono.Matraz, Color.FromArgb(243, 232, 255), Color.FromArgb(147, 51, 234), "Diagnóstico"),
            "novedad" => (Icono.Alerta, Color.FromArgb(254, 243, 199), Color.FromArgb(217, 119, 6), "Novedad"),
            "drone" => (Icono.Dron, Color.FromArgb(207, 250, 254), Color.FromArgb(8, 145, 178), "Drone"),
            _ => (Icono.Campana, VerdeSuave, Verde, "Sistema")
        };

        public static (string Titulo, Icono Icono) TipoNovedad(string tipo) => tipo switch
        {
            "insumo_bajo" => ("Insumo por acabarse", Icono.Paquete),
            "herramienta_danada" => ("Herramienta dañada", Icono.Llave),
            "problema_cultivo" => ("Problema en el cultivo", Icono.Hoja),
            _ => ("Otro", Icono.Alerta)
        };

        public static (string Texto, Color Fondo, Color Color) EstadoNovedad(string estado) => estado switch
        {
            "atendida" => ("Atendida", VerdeSuave, Verde),
            "descartada" => ("Descartada", Pista, Gris),
            _ => ("Pendiente", RojoSuave, Rojo)
        };

        public static (string Texto, Color Fondo, Color Color) UrgenciaNovedad(string urgencia) => urgencia switch
        {
            "high" => ("Alta", RojoSuave, Rojo),
            "medium" => ("Media", NaranjaSuave, Naranja),
            _ => ("Baja", Verde, Color.White)
        };

        public static int AnchoTexto(Graphics g, string texto, Font fuente) =>
            TextRenderer.MeasureText(g, texto, fuente, Size.Empty, TextFormatFlags.NoPadding).Width;
    }

    public sealed class ElementoNotificacion
    {
        public string Clave { get; init; } = string.Empty;
        public int? NotificacionId { get; init; }
        public int? SensorAlertaId { get; init; }
        public string Categoria { get; init; } = "sistema";
        public string Titulo { get; init; } = string.Empty;
        public string Mensaje { get; init; } = string.Empty;
        public string? Detalle { get; init; }
        public DateTime Fecha { get; init; }
        public bool Leida { get; init; }
        public bool EsAlerta { get; init; }
        public bool Critica { get; init; }
        public string? Destino { get; init; }
    }

    public class ChipFiltro : Control
    {
        private bool seleccionado;
        private bool sobre;

        public ChipFiltro(string texto, string valor)
        {
            Valor = valor;
            Text = texto;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Font = new Font("Segoe UI Semibold", 9F);
            BackColor = Fondo;
            Cursor = Cursors.Hand;
            Size = new Size(TextRenderer.MeasureText(texto, Font).Width + 18, 28);
        }

        public string Valor { get; }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Seleccionado
        {
            get => seleccionado;
            set
            {
                seleccionado = value;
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
            var fondo = seleccionado ? Verde : sobre ? Color.FromArgb(218, 232, 221) : Pista;
            var zona = new Rectangle(0, 0, Width - 1, Height - 1);
            Rellenar(g, zona, fondo, Height / 2F);
            TextRenderer.DrawText(g, Text, Font, zona, seleccionado ? Color.White : Gris, fondo, Centro);
        }
    }

    public class PestanasNotificaciones : Control
    {
        private static readonly Font FuentePestana = new("Segoe UI Semibold", 10.5F);
        private static readonly Font FuenteConteo = new("Segoe UI Semibold", 8F);
        private static readonly (string Texto, Icono Icono)[] Pestanas = { ("Notificaciones", Icono.Campana), ("Mis novedades", Icono.Alerta) };

        private readonly int[] conteos = new int[2];
        private int seleccionada;
        private int sobre = -1;

        public event EventHandler? CambioPestana;

        public PestanasNotificaciones()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Height = 38;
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

        public void EstablecerConteos(int notificaciones, int novedades)
        {
            conteos[0] = notificaciones;
            conteos[1] = novedades;
            Invalidate();
        }

        private Rectangle Zona(int indice)
        {
            int ancho = (Width - 8) / 2;
            return new Rectangle(indice * (ancho + 8), 0, ancho, Height - 1);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int indice = Zona(0).Contains(e.Location) ? 0 : Zona(1).Contains(e.Location) ? 1 : -1;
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
            int indice = Zona(0).Contains(e.Location) ? 0 : Zona(1).Contains(e.Location) ? 1 : -1;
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

            for (int i = 0; i < 2; i++)
            {
                var zona = Zona(i);
                bool activa = i == seleccionada;
                var fondo = activa ? Verde : i == sobre ? Color.FromArgb(214, 231, 218) : Color.FromArgb(225, 236, 227);
                Rellenar(g, zona, fondo, zona.Height / 2F);

                var color = activa ? Color.White : Verde;
                string texto = Pestanas[i].Texto;
                string numero = conteos[i].ToString();
                int anchoTexto = EstiloNotificaciones.AnchoTexto(g, texto, FuentePestana);
                int anchoBurbuja = Math.Max(20, EstiloNotificaciones.AnchoTexto(g, numero, FuenteConteo) + 10);
                int total = 16 + 8 + anchoTexto + 8 + anchoBurbuja;
                int x = zona.X + (zona.Width - total) / 2;
                int centro = zona.Y + zona.Height / 2;

                Iconos.Dibujar(g, Pestanas[i].Icono, new RectangleF(x, centro - 8, 16, 16), color, 2F);
                x += 24;
                TextRenderer.DrawText(g, texto, FuentePestana, new Rectangle(x, zona.Y, anchoTexto + 2, zona.Height), color, fondo, Izquierda);
                x += anchoTexto + 8;

                var burbuja = new Rectangle(x, centro - 10, anchoBurbuja, 20);
                var fondoBurbuja = activa ? Color.FromArgb(97, 155, 112) : Color.White;
                Rellenar(g, burbuja, fondoBurbuja, 10);
                TextRenderer.DrawText(g, numero, FuenteConteo, burbuja, activa ? Color.White : Gris, fondoBurbuja, Centro);
            }
        }
    }

    public class TarjetaNotificacion : PanelDoble
    {
        private const string TextoAtender = "Marcar como atendida";
        private const string TextoDetalle = "Ver detalle";

        private static readonly Font FuenteTitulo = new("Segoe UI Semibold", 11F);
        private static readonly Font FuenteTexto = new("Segoe UI", 9F);
        private static readonly Font FuenteDetalle = new("Segoe UI", 9F, FontStyle.Bold);
        private static readonly Font FuenteEtiqueta = new("Segoe UI Semibold", 8F);
        private static readonly Font FuenteEnlace = new("Segoe UI Semibold", 9F);
        private static readonly Font FuenteEnlaceSobre = new("Segoe UI Semibold", 9F, FontStyle.Underline);

        private readonly ElementoNotificacion elemento;
        private Rectangle zonaAtender;
        private Rectangle zonaDetalle;
        private int enlaceSobre;

        public event EventHandler? Abrir;
        public event EventHandler? Atender;

        public TarjetaNotificacion(ElementoNotificacion elemento)
        {
            this.elemento = elemento;
            BackColor = Fondo;
            ResizeRedraw = true;
            Cursor = Cursors.Hand;
            Height = elemento.EsAlerta ? 104 : 88;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Fondo);

            var estilo = EstiloNotificaciones.EstiloCategoria(elemento.Categoria);
            bool sinLeer = !elemento.EsAlerta && !elemento.Leida;
            bool apagada = !elemento.EsAlerta && elemento.Leida;
            var fondo = sinLeer ? EstiloNotificaciones.FondoSinLeer : Color.White;

            using (var ruta = Iconos.Redondeado(new RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F), 12))
            using (var relleno = new SolidBrush(fondo))
            using (var borde = new Pen(Linea))
            {
                g.FillPath(relleno, ruta);
                if (elemento.EsAlerta)
                {
                    using var barra = new SolidBrush(elemento.Critica ? Rojo : Naranja);
                    g.SetClip(ruta);
                    g.FillRectangle(barra, 0, 0, 4, Height);
                    g.ResetClip();
                }
                g.DrawPath(borde, ruta);
            }

            int x = elemento.EsAlerta ? 18 : 16;
            DibujarCajaIcono(g, new Rectangle(x, 14, 30, 30),
                apagada ? Pista : estilo.Fondo, estilo.Icono, apagada ? EstiloNotificaciones.GrisClaro : estilo.Color);

            int tx = x + 42;
            int disponible = Math.Max(120, Width - tx - 140);
            var colorTitulo = apagada ? EstiloNotificaciones.GrisClaro : Texto;
            var colorTexto = apagada ? EstiloNotificaciones.GrisClaro : Gris;

            int anchoTitulo = Math.Min(disponible, EstiloNotificaciones.AnchoTexto(g, elemento.Titulo, FuenteTitulo) + 2);
            TextRenderer.DrawText(g, elemento.Titulo, FuenteTitulo, new Rectangle(tx, 12, anchoTitulo, 22), colorTitulo, fondo, Izquierda);

            if (elemento.EsAlerta)
            {
                string texto = elemento.Critica ? "Alerta crítica" : "Advertencia";
                var colorBadge = elemento.Critica ? Rojo : Naranja;
                var fondoBadge = elemento.Critica ? RojoSuave : NaranjaSuave;
                var badge = new Rectangle(tx + anchoTitulo + 8, 13, EstiloNotificaciones.AnchoTexto(g, texto, FuenteEtiqueta) + 16, 20);
                Rellenar(g, badge, fondoBadge, 10);
                TextRenderer.DrawText(g, texto, FuenteEtiqueta, badge, colorBadge, fondoBadge, Centro);
            }

            TextRenderer.DrawText(g, elemento.Mensaje, FuenteTexto, new Rectangle(tx, 34, disponible, 18), colorTexto, fondo, Izquierda);

            int yTiempo = 58;
            if (elemento.Detalle != null)
            {
                TextRenderer.DrawText(g, elemento.Detalle, FuenteDetalle, new Rectangle(tx, 53, disponible, 18), Texto, fondo, Izquierda);
                yTiempo = 76;
            }
            TextRenderer.DrawText(g, EstiloNotificaciones.Hace(elemento.Fecha), FuenteTexto, new Rectangle(tx, yTiempo, 200, 18), colorTexto, fondo, Izquierda);

            int anchoEtiqueta = EstiloNotificaciones.AnchoTexto(g, estilo.Etiqueta, FuenteEtiqueta);
            if (sinLeer)
            {
                int ex = Width - 16 - anchoEtiqueta;
                TextRenderer.DrawText(g, estilo.Etiqueta, FuenteEtiqueta, new Rectangle(ex, 14, anchoEtiqueta + 2, 18), Gris, fondo, Izquierda);
                using var punto = new SolidBrush(Verde);
                g.FillEllipse(punto, ex - 14, 19, 7, 7);
            }
            else
            {
                var pastilla = new Rectangle(Width - 16 - anchoEtiqueta - 14, 13, anchoEtiqueta + 14, 20);
                Rellenar(g, pastilla, Pista, 10);
                TextRenderer.DrawText(g, estilo.Etiqueta, FuenteEtiqueta, pastilla, apagada ? EstiloNotificaciones.GrisClaro : Gris, Pista, Centro);
            }

            if (elemento.EsAlerta)
            {
                int anchoDetalle = EstiloNotificaciones.AnchoTexto(g, TextoDetalle, FuenteEnlace) + 2;
                int anchoAtender = EstiloNotificaciones.AnchoTexto(g, TextoAtender, FuenteEnlace) + 2;
                zonaDetalle = new Rectangle(Width - 16 - anchoDetalle, 76, anchoDetalle, 18);
                zonaAtender = new Rectangle(zonaDetalle.X - 12 - anchoAtender, 76, anchoAtender, 18);
                TextRenderer.DrawText(g, TextoAtender, enlaceSobre == 1 ? FuenteEnlaceSobre : FuenteEnlace, zonaAtender, Verde, Color.White, Izquierda);
                TextRenderer.DrawText(g, TextoDetalle, enlaceSobre == 2 ? FuenteEnlaceSobre : FuenteEnlace, zonaDetalle, Verde, Color.White, Izquierda);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int nuevo = !elemento.EsAlerta ? 0 : zonaAtender.Contains(e.Location) ? 1 : zonaDetalle.Contains(e.Location) ? 2 : 0;
            if (nuevo != enlaceSobre)
            {
                enlaceSobre = nuevo;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (enlaceSobre != 0)
            {
                enlaceSobre = 0;
                Invalidate();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            if (elemento.EsAlerta && zonaAtender.Contains(e.Location))
            {
                Atender?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                Abrir?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public class TarjetaNovedad : PanelDoble
    {
        private const int Margen = 16;
        private const TextFormatFlags Parrafo = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;

        private static readonly Font FuenteTitulo = new("Segoe UI Semibold", 11F);
        private static readonly Font FuenteTexto = new("Segoe UI", 9F);
        private static readonly Font FuenteDescripcion = new("Segoe UI", 10F);
        private static readonly Font FuenteEtiqueta = new("Segoe UI Semibold", 8.5F);
        private static readonly Font FuenteRespuestaTitulo = new("Segoe UI", 9F, FontStyle.Bold);
        private static readonly Font FuenteRespuesta = new("Segoe UI", 9F);
        private static readonly Font FuentePequena = new("Segoe UI", 7.5F);

        private readonly NovedadApi novedad;

        public TarjetaNovedad(NovedadApi novedad)
        {
            this.novedad = novedad;
            BackColor = Fondo;
            ResizeRedraw = true;
            Height = 110;
        }

        private bool TieneRespuesta => !string.IsNullOrWhiteSpace(novedad.RespuestaInstructor);

        private static int Medir(string texto, Font fuente, int ancho) =>
            TextRenderer.MeasureText(texto, fuente, new Size(Math.Max(40, ancho), int.MaxValue), Parrafo).Height;

        private (int AltoDescripcion, int TopRespuesta, int AltoRespuestaTexto, int AltoCaja, int Total) Distribucion(int ancho)
        {
            int interior = ancho - Margen * 2;
            int altoDescripcion = Medir(novedad.Descripcion, FuenteDescripcion, interior);
            int y = 62 + altoDescripcion;
            int topRespuesta = 0;
            int altoRespuesta = 0;
            int altoCaja = 0;

            if (TieneRespuesta)
            {
                topRespuesta = y + 12;
                altoRespuesta = Medir(novedad.RespuestaInstructor!, FuenteRespuesta, interior - 24);
                altoCaja = 10 + 18 + altoRespuesta + 4 + 14 + 10;
                y = topRespuesta + altoCaja;
            }

            return (altoDescripcion, topRespuesta, altoRespuesta, altoCaja, y + 16);
        }

        public void Ajustar(int ancho)
        {
            Height = Distribucion(ancho).Total;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            DibujarTarjeta(g, Size, Linea);

            var tipo = EstiloNotificaciones.TipoNovedad(novedad.Tipo);
            var estado = EstiloNotificaciones.EstadoNovedad(novedad.Estado);
            var urgencia = EstiloNotificaciones.UrgenciaNovedad(novedad.Urgencia);
            var distribucion = Distribucion(Width);

            DibujarCajaIcono(g, new Rectangle(Margen, 16, 30, 30), VerdeSuave, tipo.Icono, Verde);
            TextRenderer.DrawText(g, tipo.Titulo, FuenteTitulo, new Rectangle(58, 13, Width - 200, 20), Texto, Color.White, Izquierda);
            TextRenderer.DrawText(g, EstiloNotificaciones.Hace(novedad.CreadoEn.ToLocalTime()), FuenteTexto, new Rectangle(58, 33, 200, 16), Gris, Color.White, Izquierda);

            DibujarEtiqueta(g, estado.Texto, estado.Fondo, estado.Color, 14);
            DibujarEtiqueta(g, urgencia.Texto, urgencia.Fondo, urgencia.Color, 38);

            int interior = Width - Margen * 2;
            TextRenderer.DrawText(g, novedad.Descripcion, FuenteDescripcion,
                new Rectangle(Margen, 62, interior, distribucion.AltoDescripcion), Gris, Color.White, Parrafo);

            if (!TieneRespuesta)
            {
                return;
            }

            var caja = new Rectangle(Margen, distribucion.TopRespuesta, interior, distribucion.AltoCaja);
            using (var ruta = Iconos.Redondeado(caja, 10))
            using (var relleno = new SolidBrush(EstiloNotificaciones.FondoRespuesta))
            using (var borde = new Pen(EstiloNotificaciones.BordeRespuesta))
            {
                g.FillPath(relleno, ruta);
                g.DrawPath(borde, ruta);
            }

            int y = caja.Y + 10;
            TextRenderer.DrawText(g, "Respuesta del instructor:", FuenteRespuestaTitulo, new Rectangle(caja.X + 12, y, caja.Width - 24, 18),
                EstiloNotificaciones.VerdeRespuesta, EstiloNotificaciones.FondoRespuesta, Izquierda);
            y += 18;
            TextRenderer.DrawText(g, novedad.RespuestaInstructor, FuenteRespuesta, new Rectangle(caja.X + 12, y, caja.Width - 24, distribucion.AltoRespuestaTexto),
                EstiloNotificaciones.VerdeRespuesta, EstiloNotificaciones.FondoRespuesta, Parrafo);
            y += distribucion.AltoRespuestaTexto + 4;
            if (novedad.RespondidaEn.HasValue)
            {
                TextRenderer.DrawText(g, EstiloNotificaciones.Hace(novedad.RespondidaEn.Value.ToLocalTime()), FuentePequena,
                    new Rectangle(caja.X + 12, y, 200, 14), Gris, EstiloNotificaciones.FondoRespuesta, Izquierda);
            }
        }

        private void DibujarEtiqueta(Graphics g, string texto, Color fondo, Color color, int y)
        {
            int ancho = EstiloNotificaciones.AnchoTexto(g, texto, FuenteEtiqueta) + 16;
            var zona = new Rectangle(Width - Margen - ancho, y, ancho, 20);
            Rellenar(g, zona, fondo, 10);
            TextRenderer.DrawText(g, texto, FuenteEtiqueta, zona, color, fondo, Centro);
        }
    }

    public class EstadoVacio : PanelDoble
    {
        private const TextFormatFlags Parrafo = TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;
        private static readonly Font FuenteTitulo = new("Segoe UI", 13F, FontStyle.Bold);
        private static readonly Font FuenteTexto = new("Segoe UI", 10F);

        private readonly Icono icono;
        private readonly string titulo;
        private readonly string subtitulo;

        public EstadoVacio(Icono icono, string titulo, string subtitulo, string? textoBoton = null)
        {
            this.icono = icono;
            this.titulo = titulo;
            this.subtitulo = subtitulo;
            BackColor = Fondo;
            ResizeRedraw = true;
            Height = textoBoton == null ? 200 : 250;

            if (textoBoton != null)
            {
                Boton = new BotonRedondeado
                {
                    Text = textoBoton,
                    IconoBoton = Icono.Mas,
                    ColorFondo = Verde,
                    ColorHover = VerdeHover,
                    ColorTexto = Color.White,
                    Font = new Font("Segoe UI Semibold", 10F),
                    Radio = 10,
                    Size = new Size(176, 38),
                    BackColor = Fondo
                };
                Controls.Add(Boton);
            }
        }

        public BotonRedondeado? Boton { get; }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Boton != null)
            {
                Boton.Location = new Point((Width - Boton.Width) / 2, 192);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Fondo);

            var caja = new Rectangle(Width / 2 - 28, 36, 56, 56);
            Rellenar(g, caja, Pista, 12);
            Iconos.Dibujar(g, icono, new RectangleF(caja.X + 14, caja.Y + 14, 28, 28), Gris, 1.8F);

            TextRenderer.DrawText(g, titulo, FuenteTitulo, new Rectangle(0, 104, Width, 26), Texto, Fondo, Centro);
            int ancho = Math.Min(340, Width - 40);
            TextRenderer.DrawText(g, subtitulo, FuenteTexto, new Rectangle((Width - ancho) / 2, 134, ancho, 44), Gris, Fondo, Parrafo);
        }
    }

    public class OpcionSeleccionable : Control
    {
        private static readonly Font FuenteTitulo = new("Segoe UI Semibold", 9.5F);
        private static readonly Font FuenteSubtitulo = new("Segoe UI", 8F);

        private readonly string titulo;
        private readonly string? subtitulo;
        private readonly Icono icono;
        private readonly bool segmento;
        private bool seleccionada;
        private bool sobre;

        public event EventHandler? Elegida;

        public OpcionSeleccionable(string valor, string titulo, string? subtitulo, Icono icono, bool segmento)
        {
            Valor = valor;
            this.titulo = titulo;
            this.subtitulo = subtitulo;
            this.icono = icono;
            this.segmento = segmento;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
            Cursor = Cursors.Hand;
        }

        public string Valor { get; }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Seleccionada
        {
            get => seleccionada;
            set
            {
                seleccionada = value;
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

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left)
            {
                Elegida?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            Color fondo;
            Color borde;
            Color colorTexto;
            if (segmento)
            {
                fondo = seleccionada ? Verde : sobre ? Hover : Color.White;
                borde = seleccionada ? Verde : Linea;
                colorTexto = seleccionada ? Color.White : Texto;
            }
            else
            {
                fondo = seleccionada ? VerdeSuave : sobre ? Color.FromArgb(247, 250, 247) : Color.White;
                borde = seleccionada ? Verde : Linea;
                colorTexto = Texto;
            }

            using (var ruta = Iconos.Redondeado(new RectangleF(0.5F, 0.5F, Width - 1.5F, Height - 1.5F), 10))
            using (var relleno = new SolidBrush(fondo))
            using (var pen = new Pen(borde))
            {
                g.FillPath(relleno, ruta);
                g.DrawPath(pen, ruta);
            }

            if (segmento)
            {
                TextRenderer.DrawText(g, titulo, FuenteTitulo, new Rectangle(0, 0, Width, Height), colorTexto, fondo, Centro);
                return;
            }

            Iconos.Dibujar(g, icono, new RectangleF(Width / 2F - 9, 12, 18, 18), seleccionada ? Verde : Texto, 1.8F);
            TextRenderer.DrawText(g, titulo, FuenteTitulo, new Rectangle(4, 34, Width - 8, 18), colorTexto, fondo, Centro);
            if (subtitulo != null)
            {
                TextRenderer.DrawText(g, subtitulo, FuenteSubtitulo, new Rectangle(4, 52, Width - 8, 14), Gris, fondo, Centro);
            }
        }
    }
}