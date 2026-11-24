import os
import re
import shutil
import subprocess
import sys
import tarfile
import tempfile
from pathlib import Path

RAIZ = Path.cwd()
AV = RAIZ / "AgroSoft.Escritorio"
WIN = RAIZ / "Legado_WinForms"
CARPETA_ICONOS = RAIZ / "Iconos"

ICONOS_AVALONIA = {
    "Vistas/Drones/UiDron.cs": {
        "Avion": "Plane", "Mas": "Plus", "Camara": "Camera", "Satelite": "Satellite",
        "Lapiz": "Pencil", "Encender": "Power", "Basura": "Trash", "Calendario": "Calendar",
        "Pin": "MapPin", "Montana": "Mountain", "Imagenes": "Images", "Subir": "Upload",
        "Nube": "CloudUpload", "Alerta": "TriangleExclamationPoint", "Check": "Check",
        "CheckCirculo": "CircleCheck", "XCirculo": "CircleX", "X": "X", "Play": "Play",
        "Barras": "ChartColumn", "Info": "Info", "Bot": "Bot", "Brote": "Sprout",
        "Hoja": "Leaf", "Gotas": "Droplets", "Bombillo": "Lightbulb", "Archivo": "FileKey",
        "Cargando": "LoaderCircle", "Buscar": "Search", "Atras": "ArrowLeft",
        "Abajo": "ChevronDown", "Arriba": "ChevronUp",
    },
    "Vistas/Principal/MenuPorRol.cs": {
        "Inicio": "House", "Tareas": "ClipboardList", "Mensaje": "MessageSquare", "Hoja": "Leaf",
        "Mapa": "Map", "Alerta": "TriangleExclamationPoint", "Caja": "Package", "Libro": "BookOpen",
        "Conexiones": "Cable", "Dron": "Plane", "Bot": "Bot", "Birrete": "GraduationCap",
        "Check": "CircleCheck", "Bandeja": "Inbox", "Matraz": "FlaskConical", "Barras": "ChartColumn",
        "UsuarioCheck": "UserCheck", "Brote": "Sprout", "Usuarios": "Users", "Escudo": "Shield",
        "Ajustes": "SlidersHorizontal",
    },
    "Vistas/Inicio/UiInicio.cs": {
        "Tareas": "ClipboardList", "Reloj": "Clock", "Estrella": "Star", "Termometro": "Thermometer",
        "Gota": "Droplet", "Sol": "Sun", "Devolver": "RotateCcw", "AlertaCirculo": "CircleExclamationPoint",
        "Paquete": "Package", "Radio": "Radio", "Usuarios": "Users", "Dinero": "DollarSign",
        "UsuarioCheck": "UserCheck", "Escudo": "Shield", "Birrete": "GraduationCap", "Ajustes": "Settings",
    },
    "Vistas/AgroBot/ConversacionChat.cs": {
        "Bot": "Bot", "Imagen": "ImagePlus", "Enviar": "Send", "Destello": "Sparkles",
        "Mensaje": "MessageSquare", "Abajo": "ChevronDown", "Atras": "ArrowLeft",
    },
    "Vistas/Conexiones/ConexionesView.cs": {"Termometro": "Thermometer"},
    "Vistas/Cultivos/UiCultivo.cs": {
        "Escala": "Scale", "Recorte": "Crop", "Tareas": "ClipboardList", "Editar": "Pen",
    },
    "Vistas/Inventario/InventarioView.cs": {
        "Caja": "Package", "Entrada": "ArrowDownToLine", "Salida": "ArrowUpFromLine",
    },
    "Vistas/Territorio/UiTerreno.cs": {
        "Mapa": "Map", "Deshacer": "Undo2", "Reiniciar": "RotateCcw", "Guardar": "Save",
    },
}

ICONOS_WINDOWS = [
    ("Brote", ["sprout"]),
    ("Correo", ["mail"]),
    ("Candado", ["lock"]),
    ("Ojo", ["eye"]),
    ("OjoTachado", ["eye-off"]),
    ("Rostro", ["scan-face"]),
    ("Postura", ["person-standing"]),
    ("Microfono", ["mic"]),
    ("Cpu", ["cpu"]),
    ("Grafica", ["chart-no-axes-column", "bar-chart-2"]),
    ("Escudo", ["shield"]),
    ("Lapiz", ["pencil"]),
    ("Telefono", ["phone"]),
    ("Ubicacion", ["map-pin"]),
    ("Verificado", ["circle-check", "check-circle-2", "check-circle"]),
    ("Atras", ["chevron-left"]),
    ("Mensaje", ["message-circle"]),
    ("Ayuda", ["circle-question-mark", "circle-help", "help-circle"]),
    ("Salir", ["log-out"]),
    ("ChevronDerecha", ["chevron-right"]),
    ("Buscar", ["search"]),
    ("Matraz", ["flask-conical"]),
    ("Llave", ["key"]),
    ("Bodega", ["warehouse"]),
    ("FlechaArriba", ["arrow-up"]),
    ("FlechaAbajo", ["arrow-down"]),
    ("Menos", ["minus"]),
    ("Mas", ["plus"]),
    ("Traslado", ["arrow-right-left"]),
]

ICONOS_LUCIDE_CS = r'''using System.Drawing.Drawing2D;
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
'''

DIBUJAR_CS = r'''        public static void Dibujar(Graphics g, Icono icono, RectangleF area, Color color, float grosor = 2F)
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
'''


def leer(ruta):
    datos = Path(ruta).read_bytes().decode("utf-8")
    crlf = "\r\n" in datos
    return datos.replace("\r\n", "\n"), crlf


def escribir(ruta, texto, crlf=False):
    if crlf:
        texto = texto.replace("\n", "\r\n")
    Path(ruta).write_bytes(texto.encode("utf-8"))


def reemplazar(texto, viejo, nuevo, donde):
    if texto.count(viejo) != 1:
        sys.exit(f"ERROR: no encontré exactamente una vez este bloque en {donde}:\n{viejo[:120]}")
    return texto.replace(viejo, nuevo)


def agregar_using(texto, linea, despues, donde):
    if linea in texto:
        return texto
    return reemplazar(texto, despues, despues + linea + "\n", donde)


def obtener_tarball(temporal):
    local = os.environ.get("LUCIDE_TGZ")
    if local:
        return Path(local)
    npm = shutil.which("npm")
    if npm is None:
        sys.exit("ERROR: no encontré npm. Instala Node.js o define LUCIDE_TGZ con la ruta de un lucide-static-*.tgz.")
    print("Descargando lucide-static con npm...")
    subprocess.run([npm, "pack", "lucide-static", "--silent"], cwd=temporal, check=True)
    paquetes = sorted(Path(temporal).glob("lucide-static-*.tgz"))
    if not paquetes:
        sys.exit("ERROR: npm pack no generó el paquete lucide-static.")
    return paquetes[-1]


def copiar_svg():
    with tempfile.TemporaryDirectory() as temporal:
        tarball = obtener_tarball(temporal)
        with tarfile.open(tarball) as tar:
            disponibles = {}
            for miembro in tar.getmembers():
                p = Path(miembro.name)
                if miembro.isfile() and p.suffix == ".svg" and "icons" in p.parts:
                    disponibles[p.stem] = miembro

            elegidos = []
            faltantes = []
            for enum, candidatos in ICONOS_WINDOWS:
                nombre = next((c for c in candidatos if c in disponibles), None)
                if nombre is None:
                    faltantes.append(f"{enum}: {', '.join(candidatos)}")
                else:
                    elegidos.append((enum, nombre))
            if faltantes:
                sys.exit("ERROR: estos iconos no existen en la versión de Lucide descargada:\n  " + "\n  ".join(faltantes))

            CARPETA_ICONOS.mkdir(exist_ok=True)
            for _, nombre in elegidos:
                contenido = tar.extractfile(disponibles[nombre]).read()
                (CARPETA_ICONOS / f"{nombre}.svg").write_bytes(contenido)
    print(f"OK  Iconos/ ({len(elegidos)} SVG de Lucide)")
    return elegidos


def migrar_windows(elegidos):
    escribir(WIN / "IconosLucide.cs", ICONOS_LUCIDE_CS, True)
    print("OK  Legado_WinForms/IconosLucide.cs")

    ruta = WIN / "Iconos.cs"
    texto, crlf = leer(ruta)
    if "IconosLucide.Obtener" not in texto:
        corte = "        private static PointF[] Pts("
        if texto.count(corte) != 1:
            sys.exit("ERROR: no encontré el método Pts en Legado_WinForms/Iconos.cs")
        cabeza = texto[: texto.index(corte)]
        mapa = "\n".join(f'            [Icono.{enum}] = "{nombre}",' for enum, nombre in elegidos)
        diccionario = (
            "        private static readonly Dictionary<Icono, string> Nombres = new()\n"
            "        {\n" + mapa + "\n        };\n\n"
        )
        cabeza = reemplazar(cabeza, "    public static class Iconos\n    {\n", "    public static class Iconos\n    {\n" + diccionario, "Iconos.cs")
        escribir(ruta, cabeza + DIBUJAR_CS, crlf)
    print("OK  Legado_WinForms/Iconos.cs")

    ruta = WIN / "Trabajo_Janier.csproj"
    texto, crlf = leer(ruta)
    if "..\\Iconos\\*.svg" not in texto:
        bloque = (
            "  <ItemGroup>\n"
            '    <EmbeddedResource Include="..\\Iconos\\*.svg" LogicalName="Iconos.%(Filename)%(Extension)" />\n'
            "  </ItemGroup>\n\n</Project>"
        )
        texto = reemplazar(texto, "</Project>", bloque, "Trabajo_Janier.csproj")
        escribir(ruta, texto, crlf)
    print("OK  Legado_WinForms/Trabajo_Janier.csproj")


def migrar_avalonia():
    csproj = next(AV.glob("*.csproj"), None)
    if csproj is None:
        sys.exit("ERROR: no encontré el .csproj dentro de AgroSoft.Escritorio.")
    texto, crlf = leer(csproj)
    if "Lucide.Avalonia" not in texto:
        ancla = '<PackageReference Include="Avalonia.Fonts.Inter" Version="12.1.6" />'
        texto = reemplazar(texto, ancla, ancla + '\n        <PackageReference Include="Lucide.Avalonia" Version="0.2.29" />', csproj.name)
        escribir(csproj, texto, crlf)
    print(f"OK  AgroSoft.Escritorio/{csproj.name}")

    for rel, mapa in ICONOS_AVALONIA.items():
        ruta = AV / rel
        texto, crlf = leer(ruta)
        for nombre, kind in mapa.items():
            patron = re.compile(r'(const string ' + re.escape(nombre) + r' = )"[^"]*";')
            if len(patron.findall(texto)) != 1:
                sys.exit(f"ERROR: no encontré la constante {nombre} en {rel}")
            texto = patron.sub(lambda m: f'{m.group(1)}"{kind}";', texto)
        escribir(ruta, texto, crlf)
        print(f"OK  AgroSoft.Escritorio/{rel} ({len(mapa)} iconos)")

    rel = "Vistas/Drones/UiDron.cs"
    ruta = AV / rel
    texto, crlf = leer(ruta)
    texto = agregar_using(texto, "using Lucide.Avalonia;", "using Avalonia.Media.Imaging;\n", rel)
    if "new LucideIcon" not in texto:
        viejo = '''    public static Viewbox I(string datos, string color, double tamano = 16)
    {
        var path = new Path
        {
            Data = StreamGeometry.Parse(datos),
            Stroke = C(color),
            StrokeThickness = 2,
            StrokeLineCap = PenLineCap.Round,
            StrokeJoin = PenLineJoin.Round,
        };
        var canvas = new Canvas { Width = 24, Height = 24 };
        canvas.Children.Add(path);
        return new Viewbox { Width = tamano, Height = tamano, Child = canvas, VerticalAlignment = VerticalAlignment.Center };
    }
'''
        nuevo = '''    public static LucideIconKind Kind(string nombre) =>
        Enum.TryParse<LucideIconKind>(nombre, out var kind) ? kind : LucideIconKind.CircleQuestionMark;

    public static Viewbox I(string icono, string color, double tamano = 16)
    {
        var lucide = new LucideIcon { Kind = Kind(icono), Size = 24, StrokeWidth = 2, Foreground = C(color) };
        return new Viewbox { Width = tamano, Height = tamano, Child = lucide, VerticalAlignment = VerticalAlignment.Center };
    }
'''
        texto = reemplazar(texto, viejo, nuevo, rel)
        texto = reemplazar(texto, 'Btn(string.Empty, "ghost", "M15 18 L9 12 L15 6", clic: atras)', 'Btn(string.Empty, "ghost", "ChevronLeft", clic: atras)', rel)
    escribir(ruta, texto, crlf)
    print(f"OK  AgroSoft.Escritorio/{rel} (UiDron.I y flecha de volver)")

    rel = "Vistas/Principal/MainWindow.axaml.cs"
    ruta = AV / rel
    texto, crlf = leer(ruta)
    texto = agregar_using(texto, "using Lucide.Avalonia;", "using Avalonia.Platform;\n", rel)
    if "new LucideIcon" not in texto:
        viejo = '''        var icono = new Path { Data = StreamGeometry.Parse(opcion.Icono) };
        icono.Classes.Add("icono");

        var canvas = new Canvas { Width = 24, Height = 24 };
        canvas.Children.Add(icono);

        var contenido = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        contenido.Children.Add(new Viewbox { Width = 18, Height = 18, Child = canvas });
'''
        nuevo = '''        var contenido = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        contenido.Children.Add(new LucideIcon { Kind = UiDron.Kind(opcion.Icono), Size = 18, StrokeWidth = 2, VerticalAlignment = VerticalAlignment.Center });
'''
        texto = reemplazar(texto, viejo, nuevo, rel)
    escribir(ruta, texto, crlf)
    print(f"OK  AgroSoft.Escritorio/{rel} (botones del menú)")


def main():
    if not AV.is_dir() or not WIN.is_dir():
        sys.exit("ERROR: ejecuta el script en la raíz del repositorio (donde están AgroSoft.Escritorio y Legado_WinForms).")

    elegidos = copiar_svg()
    migrar_windows(elegidos)
    migrar_avalonia()
    print("\nListo. Recarga el proyecto en Rider/Visual Studio, restaura NuGet y compila.")


main()
