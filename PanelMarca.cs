using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Trabajo_Janier
{
    public class PanelMarca : PanelDoble
    {
        private readonly Image? logo;

        public PanelMarca()
        {
            string ruta = Path.Combine(AppContext.BaseDirectory, "Recursos", "logo_sena.png");
            logo = File.Exists(ruta) ? Image.FromFile(ruta) : null;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                logo?.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width <= 0 || Height <= 0)
            {
                return;
            }

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            using (var degradado = new LinearGradientBrush(ClientRectangle,
                Color.FromArgb(37, 101, 56), Color.FromArgb(66, 154, 85), 45F))
            {
                g.FillRectangle(degradado, ClientRectangle);
            }

            using (var circulo = new SolidBrush(Color.FromArgb(22, 255, 255, 255)))
            {
                g.FillEllipse(circulo, -111, -126, 300, 300);
                g.FillEllipse(circulo, Width - 97, Height * 0.586F - 65, 130, 130);
                g.FillEllipse(circulo, Width - 161, Height - 159, 226, 226);
            }

            g.TranslateTransform(0, (Height - 640) / 2F);

            using (var halo = Iconos.Redondeado(new RectangleF(239, 46, 112, 112), 26))
            using (var brochaHalo = new SolidBrush(Color.FromArgb(16, 255, 255, 255)))
            {
                g.FillPath(brochaHalo, halo);
            }

            using (var cuadro = Iconos.Redondeado(new RectangleF(247, 54, 96, 96), 20))
            using (var brochaCuadro = new SolidBrush(Color.FromArgb(34, 255, 255, 255)))
            {
                g.FillPath(brochaCuadro, cuadro);
            }

            Iconos.Dibujar(g, Icono.Brote, new RectangleF(270, 77, 50, 50), Color.White);

            DibujarTexto(g, "AgroSoft", 30F, FontStyle.Bold, Color.White, new RectangleF(0, 172, 590, 58), StringAlignment.Center);
            DibujarTexto(g, "Sistema de Gestión Agrícola para el\nSector Agropecuario", 12F, FontStyle.Regular,
                Color.FromArgb(214, 236, 220), new RectangleF(95, 230, 400, 56), StringAlignment.Center);

            DibujarPildora(g, 331, Icono.Brote, "Unidades productivas y cosechas");
            DibujarPildora(g, 387, Icono.Cpu, "Monitoreo IoT en tiempo real");
            DibujarPildora(g, 443, Icono.Grafica, "Reportes y análisis de producción");

            if (logo != null)
            {
                g.DrawImage(logo, new Rectangle(190, 537, 38, 38));
            }

            DibujarTexto(g, "SENA COLOMBIA", 9.5F, FontStyle.Bold, Color.White, new RectangleF(238, 537, 240, 20), StringAlignment.Near);
            DibujarTexto(g, "Servicio Nacional de Aprendizaje", 8F, FontStyle.Regular,
                Color.FromArgb(200, 228, 208), new RectangleF(238, 556, 240, 18), StringAlignment.Near);
        }

        private static void DibujarPildora(Graphics g, int y, Icono icono, string texto)
        {
            using (var ruta = Iconos.Redondeado(new RectangleF(131, y, 323, 44), 13))
            using (var brocha = new SolidBrush(Color.FromArgb(30, 255, 255, 255)))
            {
                g.FillPath(brocha, ruta);
            }

            Iconos.Dibujar(g, icono, new RectangleF(148, y + 13, 18, 18), Color.FromArgb(232, 245, 236));
            using var fuente = new Font("Segoe UI Semibold", 10.5F);
            using var brochaTexto = new SolidBrush(Color.FromArgb(232, 245, 236));
            using var formato = new StringFormat { LineAlignment = StringAlignment.Center };
            g.DrawString(texto, fuente, brochaTexto, new RectangleF(178, y, 270, 44), formato);
        }

        private static void DibujarTexto(Graphics g, string texto, float tamano, FontStyle estilo, Color color, RectangleF area, StringAlignment alineacion)
        {
            using var fuente = new Font("Segoe UI", tamano, estilo);
            using var brocha = new SolidBrush(color);
            using var formato = new StringFormat { Alignment = alineacion, LineAlignment = StringAlignment.Center };
            g.DrawString(texto, fuente, brocha, area, formato);
        }
    }
}