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

        private static PointF[] Pts(params float[] v)
        {
            var puntos = new PointF[v.Length / 2];
            for (int i = 0; i < puntos.Length; i++)
            {
                puntos[i] = new PointF(v[i * 2], v[i * 2 + 1]);
            }
            return puntos;
        }

        public static void Dibujar(Graphics g, Icono icono, RectangleF area, Color color, float grosor = 2F)
        {
            if (icono == Icono.Ninguno)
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

            switch (icono)
            {
                case Icono.Brote:
                    g.DrawLine(p, 7, 20, 17, 20);
                    g.DrawBezier(p, 10, 20, 15.5F, 17.5F, 10.8F, 13.6F, 13, 10);
                    g.DrawBeziers(p, Pts(9.5F, 9.4F, 10.6F, 10.2F, 11.3F, 11.6F, 11.8F, 13.1F, 9.8F, 13.5F, 8.3F, 13.5F, 7, 12.8F, 5.8F, 12.2F, 4.7F, 10.9F, 4, 8.6F, 6.8F, 8.1F, 8.4F, 8.6F, 9.5F, 9.4F));
                    g.DrawBeziers(p, Pts(14.1F, 6, 13.4F, 7.1F, 13, 8.5F, 13, 10, 14.9F, 9.9F, 16.3F, 9.4F, 17.3F, 8.6F, 18.3F, 7.6F, 18.9F, 6.3F, 19, 4, 16.3F, 4.1F, 15, 5, 14.1F, 6));
                    break;
                case Icono.Correo:
                    using (var ruta = Redondeado(new RectangleF(2, 4, 20, 16), 2))
                    {
                        g.DrawPath(p, ruta);
                    }
                    g.DrawLines(p, Pts(22, 7, 12, 13, 2, 7));
                    break;
                case Icono.Candado:
                    using (var ruta = Redondeado(new RectangleF(3, 11, 18, 11), 2))
                    {
                        g.DrawPath(p, ruta);
                    }
                    g.DrawLine(p, 7, 11, 7, 7);
                    g.DrawArc(p, 7, 2, 10, 10, 180, 180);
                    g.DrawLine(p, 17, 7, 17, 11);
                    break;
                case Icono.Ojo:
                case Icono.OjoTachado:
                    g.DrawBezier(p, 2, 12, 5, 5.5F, 19, 5.5F, 22, 12);
                    g.DrawBezier(p, 2, 12, 5, 18.5F, 19, 18.5F, 22, 12);
                    g.DrawEllipse(p, 9, 9, 6, 6);
                    if (icono == Icono.OjoTachado)
                    {
                        g.DrawLine(p, 3, 3, 21, 21);
                    }
                    break;
                case Icono.Rostro:
                    g.DrawLines(p, Pts(3, 7, 3, 3, 7, 3));
                    g.DrawLines(p, Pts(17, 3, 21, 3, 21, 7));
                    g.DrawLines(p, Pts(21, 17, 21, 21, 17, 21));
                    g.DrawLines(p, Pts(7, 21, 3, 21, 3, 17));
                    g.DrawBezier(p, 8, 14, 9.5F, 16, 14.5F, 16, 16, 14);
                    g.DrawLine(p, 9, 9, 9, 9.5F);
                    g.DrawLine(p, 15, 9, 15, 9.5F);
                    break;
                case Icono.Postura:
                    g.DrawEllipse(p, 11, 4, 2, 2);
                    g.DrawLines(p, Pts(9, 20, 12, 14, 15, 20));
                    g.DrawLines(p, Pts(6, 8, 12, 10, 18, 8));
                    g.DrawLine(p, 12, 10, 12, 14);
                    break;
                case Icono.Microfono:
                    using (var ruta = Redondeado(new RectangleF(9, 2, 6, 13), 3))
                    {
                        g.DrawPath(p, ruta);
                    }
                    g.DrawLine(p, 19, 10, 19, 12);
                    g.DrawLine(p, 5, 10, 5, 12);
                    g.DrawArc(p, 5, 5, 14, 14, 0, 180);
                    g.DrawLine(p, 12, 19, 12, 22);
                    break;
                case Icono.Cpu:
                    using (var ruta = Redondeado(new RectangleF(5, 5, 14, 14), 2))
                    {
                        g.DrawPath(p, ruta);
                    }
                    g.DrawRectangle(p, 9, 9, 6, 6);
                    foreach (float c in new[] { 9F, 15F })
                    {
                        g.DrawLine(p, c, 2, c, 5);
                        g.DrawLine(p, c, 19, c, 22);
                        g.DrawLine(p, 2, c, 5, c);
                        g.DrawLine(p, 19, c, 22, c);
                    }
                    break;
                case Icono.Grafica:
                    g.DrawLine(p, 18, 20, 18, 10);
                    g.DrawLine(p, 12, 20, 12, 4);
                    g.DrawLine(p, 6, 20, 6, 14);
                    break;
                case Icono.Escudo:
                    using (var ruta = new GraphicsPath())
                    {
                        ruta.AddLine(4, 6, 12, 2.5F);
                        ruta.AddLine(12, 2.5F, 20, 6);
                        ruta.AddLine(20, 6, 20, 13);
                        ruta.AddBezier(20, 13, 20, 18, 16.5F, 20.5F, 12, 22);
                        ruta.AddBezier(12, 22, 7.5F, 20.5F, 4, 18, 4, 13);
                        ruta.CloseFigure();
                        g.DrawPath(p, ruta);
                    }
                    break;
                case Icono.Lapiz:
                    g.DrawPolygon(p, Pts(16.5F, 3.5F, 20.5F, 7.5F, 8, 20, 3.5F, 20.5F, 4, 16));
                    g.DrawLine(p, 14, 6, 18, 10);
                    break;
                case Icono.Telefono:
                    using (var ruta = new GraphicsPath())
                    {
                        ruta.AddLine(5, 3, 9, 3);
                        ruta.AddLine(9, 3, 10.5F, 8);
                        ruta.AddLine(10.5F, 8, 8.5F, 9.5F);
                        ruta.AddBezier(8.5F, 9.5F, 9.8F, 12, 12, 14.2F, 14.5F, 15.5F);
                        ruta.AddLine(14.5F, 15.5F, 16, 13.5F);
                        ruta.AddLine(16, 13.5F, 21, 15);
                        ruta.AddLine(21, 15, 21, 19);
                        ruta.AddBezier(21, 19, 21, 20.2F, 20, 21, 19, 21);
                        ruta.AddBezier(19, 21, 10, 20.5F, 3.5F, 14, 3, 5);
                        ruta.AddBezier(3, 5, 3, 3.8F, 3.8F, 3, 5, 3);
                        ruta.CloseFigure();
                        g.DrawPath(p, ruta);
                    }
                    break;
                case Icono.Ubicacion:
                    using (var ruta = new GraphicsPath())
                    {
                        ruta.AddBezier(12, 22, 8.5F, 18.5F, 5, 14.5F, 5, 10);
                        ruta.AddArc(5, 3, 14, 14, 180, 180);
                        ruta.AddBezier(19, 10, 19, 14.5F, 15.5F, 18.5F, 12, 22);
                        ruta.CloseFigure();
                        g.DrawPath(p, ruta);
                    }
                    g.DrawEllipse(p, 9.5F, 7.5F, 5, 5);
                    break;
                case Icono.Verificado:
                    g.DrawEllipse(p, 2, 2, 20, 20);
                    g.DrawLines(p, Pts(8, 12, 11, 15, 16, 9));
                    break;
                case Icono.Atras:
                    g.DrawLines(p, Pts(15, 18, 9, 12, 15, 6));
                    break;
                case Icono.Mensaje:
                    g.DrawArc(p, 3, 3, 18, 18, 150, 330);
                    g.DrawLines(p, Pts(4.2F, 16.5F, 2.5F, 21.5F, 7.5F, 19.8F));
                    break;
                case Icono.Ayuda:
                    g.DrawEllipse(p, 2, 2, 20, 20);
                    g.DrawBezier(p, 9.1F, 9, 9.6F, 6.6F, 14.9F, 6.5F, 14.9F, 10);
                    g.DrawBezier(p, 14.9F, 10, 14.9F, 12, 12, 12.5F, 12, 14);
                    g.DrawLine(p, 12, 17, 12, 17.1F);
                    break;
                case Icono.Salir:
                    g.DrawLines(p, Pts(9, 3, 5, 3, 3, 5, 3, 19, 5, 21, 9, 21));
                    g.DrawLines(p, Pts(16, 17, 21, 12, 16, 7));
                    g.DrawLine(p, 21, 12, 9, 12);
                    break;
                case Icono.ChevronDerecha:
                    g.DrawLines(p, Pts(9, 18, 15, 12, 9, 6));
                    break;
                case Icono.Buscar:
                    g.DrawEllipse(p, 3, 3, 16, 16);
                    g.DrawLine(p, 21, 21, 16.7F, 16.7F);
                    break;
                case Icono.Matraz:
                    g.DrawLines(p, Pts(10, 2, 10, 9.5F, 4.7F, 20.3F, 5.6F, 22, 18.4F, 22, 19.3F, 20.3F, 14, 9.5F, 14, 2));
                    g.DrawLine(p, 8.5F, 2, 15.5F, 2);
                    g.DrawLine(p, 7, 16, 17, 16);
                    break;
                case Icono.Llave:
                    g.DrawArc(p, 10, 2, 12, 12, 340, 310);
                    g.DrawLines(p, Pts(18.05F, 2.36F, 16.5F, 5.5F, 18.5F, 7.5F, 21.64F, 5.95F));
                    g.DrawLine(p, 11.76F, 12.24F, 4, 20);
                    break;
                case Icono.Bodega:
                    g.DrawPolygon(p, Pts(2, 21, 2, 8, 12, 3.5F, 22, 8, 22, 21));
                    g.DrawRectangle(p, 6, 10, 12, 11);
                    g.DrawLine(p, 6, 14, 18, 14);
                    g.DrawLine(p, 6, 18, 18, 18);
                    break;
                case Icono.FlechaArriba:
                    g.DrawLine(p, 12, 19, 12, 5);
                    g.DrawLines(p, Pts(5, 12, 12, 5, 19, 12));
                    break;
                case Icono.FlechaAbajo:
                    g.DrawLine(p, 12, 5, 12, 19);
                    g.DrawLines(p, Pts(19, 12, 12, 19, 5, 12));
                    break;
                case Icono.Menos:
                    g.DrawLine(p, 5, 12, 19, 12);
                    break;
                case Icono.Mas:
                    g.DrawLine(p, 5, 12, 19, 12);
                    g.DrawLine(p, 12, 5, 12, 19);
                    break;
                case Icono.Traslado:
                    g.DrawLine(p, 3, 8, 21, 8);
                    g.DrawLines(p, Pts(17, 4, 21, 8, 17, 12));
                    g.DrawLine(p, 21, 16, 3, 16);
                    g.DrawLines(p, Pts(7, 12, 3, 16, 7, 20));
                    break;
            }

            g.Restore(estado);
        }
    }
}