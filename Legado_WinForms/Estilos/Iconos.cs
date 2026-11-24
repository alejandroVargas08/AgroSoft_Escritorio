using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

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
        Traslado,
        Campana,
        Alerta,
        Check,
        Paquete,
        Calendario,
        Hoja,
        Dron,
        Cerrar,
        Casa,
        Triangulo,
        Usuario,
        Engranaje,
        Enchufe,
        Menu,
        MisTareas,
        LotesSublotes
    }

    public static class Iconos
    {
        private static readonly string Carpeta = Path.Combine(AppContext.BaseDirectory, "Iconos");
        private static readonly Dictionary<Icono, Bitmap?> Originales = new();
        private static readonly Dictionary<(Icono Icono, int Color), Bitmap> Coloreados = new();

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
            if (icono == Icono.Ninguno)
            {
                return;
            }

            var imagen = Coloreado(icono, color);
            if (imagen == null)
            {
                return;
            }

            var estado = g.Save();
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.DrawImage(imagen, area);
            g.Restore(estado);
        }

        private static Bitmap? Original(Icono icono)
        {
            if (Originales.TryGetValue(icono, out var guardado))
            {
                return guardado;
            }

            Bitmap? cargado = null;
            string ruta = Path.Combine(Carpeta, $"{icono}.png");
            if (File.Exists(ruta))
            {
                using var archivo = new Bitmap(ruta);
                cargado = new Bitmap(archivo);
            }

            Originales[icono] = cargado;
            return cargado;
        }

        private static Bitmap? Coloreado(Icono icono, Color color)
        {
            var clave = (icono, color.ToArgb());
            if (Coloreados.TryGetValue(clave, out var guardado))
            {
                return guardado;
            }

            var original = Original(icono);
            if (original == null)
            {
                return null;
            }

            var resultado = new Bitmap(original.Width, original.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(resultado))
            using (var atributos = new ImageAttributes())
            {
                atributos.SetColorMatrix(new ColorMatrix(new[]
                {
                    new float[] { 0, 0, 0, 0, 0 },
                    new float[] { 0, 0, 0, 0, 0 },
                    new float[] { 0, 0, 0, 0, 0 },
                    new float[] { 0, 0, 0, color.A / 255F, 0 },
                    new float[] { color.R / 255F, color.G / 255F, color.B / 255F, 0, 1 }
                }));
                g.DrawImage(original, new Rectangle(0, 0, original.Width, original.Height),
                    0, 0, original.Width, original.Height, GraphicsUnit.Pixel, atributos);
            }

            Coloreados[clave] = resultado;
            return resultado;
        }
    }
}