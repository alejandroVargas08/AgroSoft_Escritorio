using System.Drawing.Drawing2D;

namespace Trabajo_Janier
{
    public enum Icono
    {
        Ninguno,
        Brote,
        Correo,
        Candado,
        Ojo,
        OjoTachado,
        Rostro,
        Postura,
        Microfono,
        Cpu,
        Grafica,
        Escudo,
        Lapiz,
        Telefono,
        Ubicacion,
        Verificado,
        Atras,
        Mensaje,
        Ayuda,
        Salir,
        ChevronDerecha,
        Buscar,
        Matraz,
        Llave,
        Bodega,
        FlechaArriba,
        FlechaAbajo,
        Menos,
        Mas,
        Traslado
    }

    public static class Iconos
    {
        private static readonly Dictionary<Icono, string> Nombres = new()
        {
            [Icono.Brote] = "sprout",
            [Icono.Correo] = "mail",
            [Icono.Candado] = "lock",
            [Icono.Ojo] = "eye",
            [Icono.OjoTachado] = "eye-off",
            [Icono.Rostro] = "scan-face",
            [Icono.Postura] = "person-standing",
            [Icono.Microfono] = "mic",
            [Icono.Cpu] = "cpu",
            [Icono.Grafica] = "chart-no-axes-column",
            [Icono.Escudo] = "shield",
            [Icono.Lapiz] = "pencil",
            [Icono.Telefono] = "phone",
            [Icono.Ubicacion] = "map-pin",
            [Icono.Verificado] = "circle-check",
            [Icono.Atras] = "chevron-left",
            [Icono.Mensaje] = "message-circle",
            [Icono.Ayuda] = "circle-question-mark",
            [Icono.Salir] = "log-out",
            [Icono.ChevronDerecha] = "chevron-right",
            [Icono.Buscar] = "search",
            [Icono.Matraz] = "flask-conical",
            [Icono.Llave] = "key",
            [Icono.Bodega] = "warehouse",
            [Icono.FlechaArriba] = "arrow-up",
            [Icono.FlechaAbajo] = "arrow-down",
            [Icono.Menos] = "minus",
            [Icono.Mas] = "plus",
            [Icono.Traslado] = "arrow-right-left",
        };

        public static GraphicsPath Redondeado(RectangleF r, float radio)
        {
            float d = radio * 2;
            var ruta = new GraphicsPath();
            ruta.AddArc(r.X, r.Y, d, d, 180, 90);
            ruta.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            ruta.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            ruta.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            ruta.CloseFigure();
            return ruta;
        }

        public static void Dibujar(Graphics g, Icono icono, RectangleF area, Color color, float grosor = 2F)
        {
            if (icono == Icono.Ninguno || !Nombres.TryGetValue(icono, out var nombre))
            {
                return;
            }

            var ruta = IconosLucide.Obtener(nombre);
            if (ruta == null)
            {
                return;
            }

            var estado = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(area.X, area.Y);
            g.ScaleTransform(area.Width / 24F, area.Height / 24F);

            using var p = new Pen(color, grosor)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };
            g.DrawPath(p, ruta);

            g.Restore(estado);
        }
    }
}
