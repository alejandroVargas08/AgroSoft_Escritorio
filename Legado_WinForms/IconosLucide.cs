using System.Drawing.Drawing2D;
using System.Globalization;
using System.Reflection;
using System.Xml.Linq;

namespace Trabajo_Janier
{
    internal static class IconosLucide
    {
        private static readonly Dictionary<string, GraphicsPath?> Cache = new();
        private static readonly object Bloqueo = new();

        public static GraphicsPath? Obtener(string nombre)
        {
            lock (Bloqueo)
            {
                if (Cache.TryGetValue(nombre, out var guardada))
                {
                    return guardada;
                }

                GraphicsPath? ruta = null;
                using (var flujo = Assembly.GetExecutingAssembly().GetManifestResourceStream($"Iconos.{nombre}.svg"))
                {
                    if (flujo != null)
                    {
                        var raiz = XDocument.Load(flujo).Root;
                        if (raiz != null)
                        {
                            ruta = Construir(raiz);
                        }
                    }
                }

                Cache[nombre] = ruta;
                return ruta;
            }
        }

        private static GraphicsPath Construir(XElement svg)
        {
            var ruta = new GraphicsPath(FillMode.Winding);
            foreach (var e in svg.Elements())
            {
                switch (e.Name.LocalName)
                {
                    case "path":
                        AgregarTrazado(ruta, (string?)e.Attribute("d") ?? string.Empty);
                        break;
                    case "circle":
                        ruta.StartFigure();
                        ruta.AddEllipse(Atributo(e, "cx") - Atributo(e, "r"), Atributo(e, "cy") - Atributo(e, "r"), Atributo(e, "r") * 2F, Atributo(e, "r") * 2F);
                        break;
                    case "ellipse":
                        ruta.StartFigure();
                        ruta.AddEllipse(Atributo(e, "cx") - Atributo(e, "rx"), Atributo(e, "cy") - Atributo(e, "ry"), Atributo(e, "rx") * 2F, Atributo(e, "ry") * 2F);
                        break;
                    case "rect":
                        AgregarRectangulo(ruta, Atributo(e, "x"), Atributo(e, "y"), Atributo(e, "width"), Atributo(e, "height"), Math.Max(Atributo(e, "rx"), Atributo(e, "ry")));
                        break;
                    case "line":
                        ruta.StartFigure();
                        ruta.AddLine(Atributo(e, "x1"), Atributo(e, "y1"), Atributo(e, "x2"), Atributo(e, "y2"));
                        break;
                    case "polyline":
                        AgregarPuntos(ruta, (string?)e.Attribute("points") ?? string.Empty, false);
                        break;
                    case "polygon":
                        AgregarPuntos(ruta, (string?)e.Attribute("points") ?? string.Empty, true);
                        break;
                }
            }
            return ruta;
        }

        private static float Atributo(XElement e, string nombre) =>
            float.TryParse((string?)e.Attribute(nombre), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0F;

        private static void AgregarRectangulo(GraphicsPath ruta, float x, float y, float ancho, float alto, float radio)
        {
            ruta.StartFigure();
            if (radio <= 0F)
            {
                ruta.AddRectangle(new RectangleF(x, y, ancho, alto));
                return;
            }

            using var redondeado = Iconos.Redondeado(new RectangleF(x, y, ancho, alto), radio);
            ruta.AddPath(redondeado, false);
        }

        private static void AgregarPuntos(GraphicsPath ruta, string texto, bool cerrar)
        {
            var valores = texto.Split(new[] { ' ', ',', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(t => float.Parse(t, CultureInfo.InvariantCulture))
                .ToArray();
            if (valores.Length < 4)
            {
                return;
            }

            var puntos = new PointF[valores.Length / 2];
            for (int k = 0; k < puntos.Length; k++)
            {
                puntos[k] = new PointF(valores[k * 2], valores[k * 2 + 1]);
            }

            ruta.StartFigure();
            ruta.AddLines(puntos);
            if (cerrar)
            {
                ruta.CloseFigure();
            }
        }

        private static void AgregarTrazado(GraphicsPath ruta, string d)
        {
            int i = 0;
            char cmd = '\0';
            char previo = '\0';
            float cx = 0F, cy = 0F, inicioX = 0F, inicioY = 0F, ctrlX = 0F, ctrlY = 0F;
            bool cerrado = true;

            while (true)
            {
                SaltarSeparadores(d, ref i);
                if (i >= d.Length)
                {
                    break;
                }

                if (char.IsLetter(d[i]))
                {
                    cmd = d[i++];
                }
                else if (cmd == 'M')
                {
                    cmd = 'L';
                }
                else if (cmd == 'm')
                {
                    cmd = 'l';
                }
                else if (cmd == '\0' || cmd == 'Z' || cmd == 'z')
                {
                    break;
                }

                bool relativo = char.IsLower(cmd);
                float bx = relativo ? cx : 0F;
                float by = relativo ? cy : 0F;
                char mayus = char.ToUpperInvariant(cmd);

                if (mayus != 'M' && mayus != 'Z' && cerrado)
                {
                    ruta.StartFigure();
                    cerrado = false;
                }

                switch (mayus)
                {
                    case 'M':
                    {
                        float x = Numero(d, ref i) + bx;
                        float y = Numero(d, ref i) + by;
                        ruta.StartFigure();
                        cx = inicioX = x;
                        cy = inicioY = y;
                        cerrado = false;
                        break;
                    }
                    case 'L':
                    {
                        float x = Numero(d, ref i) + bx;
                        float y = Numero(d, ref i) + by;
                        ruta.AddLine(cx, cy, x, y);
                        cx = x;
                        cy = y;
                        break;
                    }
                    case 'H':
                    {
                        float x = Numero(d, ref i) + bx;
                        ruta.AddLine(cx, cy, x, cy);
                        cx = x;
                        break;
                    }
                    case 'V':
                    {
                        float y = Numero(d, ref i) + by;
                        ruta.AddLine(cx, cy, cx, y);
                        cy = y;
                        break;
                    }
                    case 'C':
                    {
                        float x1 = Numero(d, ref i) + bx;
                        float y1 = Numero(d, ref i) + by;
                        float x2 = Numero(d, ref i) + bx;
                        float y2 = Numero(d, ref i) + by;
                        float x = Numero(d, ref i) + bx;
                        float y = Numero(d, ref i) + by;
                        ruta.AddBezier(cx, cy, x1, y1, x2, y2, x, y);
                        ctrlX = x2;
                        ctrlY = y2;
                        cx = x;
                        cy = y;
                        break;
                    }
                    case 'S':
                    {
                        float x2 = Numero(d, ref i) + bx;
                        float y2 = Numero(d, ref i) + by;
                        float x = Numero(d, ref i) + bx;
                        float y = Numero(d, ref i) + by;
                        bool refleja = previo == 'C' || previo == 'S';
                        float x1 = refleja ? 2F * cx - ctrlX : cx;
                        float y1 = refleja ? 2F * cy - ctrlY : cy;
                        ruta.AddBezier(cx, cy, x1, y1, x2, y2, x, y);
                        ctrlX = x2;
                        ctrlY = y2;
                        cx = x;
                        cy = y;
                        break;
                    }
                    case 'Q':
                    {
                        float qx = Numero(d, ref i) + bx;
                        float qy = Numero(d, ref i) + by;
                        float x = Numero(d, ref i) + bx;
                        float y = Numero(d, ref i) + by;
                        AgregarCuadratica(ruta, cx, cy, qx, qy, x, y);
                        ctrlX = qx;
                        ctrlY = qy;
                        cx = x;
                        cy = y;
                        break;
                    }
                    case 'T':
                    {
                        float x = Numero(d, ref i) + bx;
                        float y = Numero(d, ref i) + by;
                        bool refleja = previo == 'Q' || previo == 'T';
                        float qx = refleja ? 2F * cx - ctrlX : cx;
                        float qy = refleja ? 2F * cy - ctrlY : cy;
                        AgregarCuadratica(ruta, cx, cy, qx, qy, x, y);
                        ctrlX = qx;
                        ctrlY = qy;
                        cx = x;
                        cy = y;
                        break;
                    }
                    case 'A':
                    {
                        float rx = Numero(d, ref i);
                        float ry = Numero(d, ref i);
                        float rotacion = Numero(d, ref i);
                        bool grande = Bandera(d, ref i);
                        bool barrido = Bandera(d, ref i);
                        float x = Numero(d, ref i) + bx;
                        float y = Numero(d, ref i) + by;
                        AgregarArco(ruta, cx, cy, rx, ry, rotacion, grande, barrido, x, y);
                        cx = x;
                        cy = y;
                        break;
                    }
                    case 'Z':
                    {
                        ruta.CloseFigure();
                        cx = inicioX;
                        cy = inicioY;
                        cerrado = true;
                        break;
                    }
                    default:
                        return;
                }

                previo = mayus;
            }
        }

        private static void AgregarCuadratica(GraphicsPath ruta, float x0, float y0, float qx, float qy, float x, float y)
        {
            float c1x = x0 + 2F / 3F * (qx - x0);
            float c1y = y0 + 2F / 3F * (qy - y0);
            float c2x = x + 2F / 3F * (qx - x);
            float c2y = y + 2F / 3F * (qy - y);
            ruta.AddBezier(x0, y0, c1x, c1y, c2x, c2y, x, y);
        }

        private static void AgregarArco(GraphicsPath ruta, float x1, float y1, float radioX, float radioY, float rotacionGrados, bool grande, bool barrido, float x2, float y2)
        {
            if (x1 == x2 && y1 == y2)
            {
                return;
            }

            double rx = Math.Abs(radioX);
            double ry = Math.Abs(radioY);
            if (rx == 0 || ry == 0)
            {
                ruta.AddLine(x1, y1, x2, y2);
                return;
            }

            double phi = rotacionGrados * Math.PI / 180.0;
            double cosPhi = Math.Cos(phi);
            double sinPhi = Math.Sin(phi);
            double dx = (x1 - x2) / 2.0;
            double dy = (y1 - y2) / 2.0;
            double x1p = cosPhi * dx + sinPhi * dy;
            double y1p = -sinPhi * dx + cosPhi * dy;

            double lambda = x1p * x1p / (rx * rx) + y1p * y1p / (ry * ry);
            if (lambda > 1.0)
            {
                double escala = Math.Sqrt(lambda);
                rx *= escala;
                ry *= escala;
            }

            double rx2 = rx * rx;
            double ry2 = ry * ry;
            double numerador = rx2 * ry2 - rx2 * y1p * y1p - ry2 * x1p * x1p;
            double denominador = rx2 * y1p * y1p + ry2 * x1p * x1p;
            double coef = Math.Sqrt(Math.Max(0.0, numerador / denominador));
            if (grande == barrido)
            {
                coef = -coef;
            }

            double cxp = coef * (rx * y1p / ry);
            double cyp = coef * -(ry * x1p / rx);
            double centroX = cosPhi * cxp - sinPhi * cyp + (x1 + x2) / 2.0;
            double centroY = sinPhi * cxp + cosPhi * cyp + (y1 + y2) / 2.0;

            double theta1 = Math.Atan2((y1p - cyp) / ry, (x1p - cxp) / rx);
            double theta2 = Math.Atan2((-y1p - cyp) / ry, (-x1p - cxp) / rx);
            double delta = theta2 - theta1;
            if (barrido && delta < 0)
            {
                delta += 2.0 * Math.PI;
            }
            else if (!barrido && delta > 0)
            {
                delta -= 2.0 * Math.PI;
            }

            int segmentos = Math.Max(1, (int)Math.Ceiling(Math.Abs(delta) / (Math.PI / 2.0) - 1e-9));
            double paso = delta / segmentos;
            double k = 4.0 / 3.0 * Math.Tan(paso / 4.0);

            double angulo = theta1;
            float px = x1;
            float py = y1;
            for (int s = 0; s < segmentos; s++)
            {
                double siguiente = angulo + paso;
                double cos1 = Math.Cos(angulo), sin1 = Math.Sin(angulo);
                double cos2 = Math.Cos(siguiente), sin2 = Math.Sin(siguiente);

                PointF p1 = Elipse(centroX, centroY, rx, ry, cosPhi, sinPhi, cos1 - k * sin1, sin1 + k * cos1);
                PointF p2 = Elipse(centroX, centroY, rx, ry, cosPhi, sinPhi, cos2 + k * sin2, sin2 - k * cos2);
                PointF p3 = s == segmentos - 1
                    ? new PointF(x2, y2)
                    : Elipse(centroX, centroY, rx, ry, cosPhi, sinPhi, cos2, sin2);

                ruta.AddBezier(px, py, p1.X, p1.Y, p2.X, p2.Y, p3.X, p3.Y);
                px = p3.X;
                py = p3.Y;
                angulo = siguiente;
            }
        }

        private static PointF Elipse(double cx, double cy, double rx, double ry, double cosPhi, double sinPhi, double ux, double uy) =>
            new((float)(cx + rx * cosPhi * ux - ry * sinPhi * uy), (float)(cy + rx * sinPhi * ux + ry * cosPhi * uy));

        private static void SaltarSeparadores(string s, ref int i)
        {
            while (i < s.Length && (char.IsWhiteSpace(s[i]) || s[i] == ','))
            {
                i++;
            }
        }

        private static bool Bandera(string s, ref int i)
        {
            SaltarSeparadores(s, ref i);
            if (i >= s.Length)
            {
                return false;
            }

            return s[i++] == '1';
        }

        private static float Numero(string s, ref int i)
        {
            SaltarSeparadores(s, ref i);
            int inicio = i;
            if (i < s.Length && (s[i] == '+' || s[i] == '-'))
            {
                i++;
            }
            while (i < s.Length && char.IsDigit(s[i]))
            {
                i++;
            }
            if (i < s.Length && s[i] == '.')
            {
                i++;
                while (i < s.Length && char.IsDigit(s[i]))
                {
                    i++;
                }
            }
            if (i < s.Length && (s[i] == 'e' || s[i] == 'E'))
            {
                int antes = i;
                i++;
                if (i < s.Length && (s[i] == '+' || s[i] == '-'))
                {
                    i++;
                }
                if (i < s.Length && char.IsDigit(s[i]))
                {
                    while (i < s.Length && char.IsDigit(s[i]))
                    {
                        i++;
                    }
                }
                else
                {
                    i = antes;
                }
            }

            if (i == inicio)
            {
                i++;
                return 0F;
            }

            return float.TryParse(s.AsSpan(inicio, i - inicio), NumberStyles.Float, CultureInfo.InvariantCulture, out var valor) ? valor : 0F;
        }
    }
}
