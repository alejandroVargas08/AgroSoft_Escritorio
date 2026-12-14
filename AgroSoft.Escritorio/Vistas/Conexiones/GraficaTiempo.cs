using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Conexiones;

/// <summary>Un punto en hora de Colombia. <see cref="Minutos"/> &gt; 0 si es un promedio de ese intervalo (que empieza en <see cref="Hora"/>).</summary>
public readonly record struct PuntoSerie(DateTime Hora, double Valor, int Minutos = 0);

public sealed record SerieTiempo(string Clave, string Nombre, string Color, string Unidad, bool EjeDerecho, IReadOnlyList<PuntoSerie> Puntos);

public sealed record EjeTiempoY(double Min, double Max, double Paso, string Titulo);

/// <summary>Todo lo que dibuja <see cref="GraficaTiempo"/>: ventana de tiempo, series visibles y ejes.</summary>
public sealed record DatosGraficaTiempo(
    DateTime Desde, DateTime Hasta, TimeSpan PasoMarcas, string FormatoHora, TimeSpan HuecoMaximo,
    List<SerieTiempo> Series, EjeTiempoY Izquierdo, EjeTiempoY? Derecho,
    double? LimiteMin = null, double? LimiteMax = null, string MensajeVacio = "Esperando lecturas de la estación…");

/// <summary>
/// Gráfica de líneas con eje X de tiempo real (no por índices): líneas suavizadas sin rebasar los datos,
/// cortadas donde faltan lecturas, marcador solo en el último punto y en el punto bajo el mouse.
/// Los datos se cambian con <see cref="Datos"/> sin recrear el control (así el tooltip no parpadea).
/// </summary>
public class GraficaTiempo : Control
{
    private const double Izquierda = 44;
    private const double Arriba = 26;
    private const double Abajo = 26;
    private const double GrosorLinea = 2.4;

    private DatosGraficaTiempo? datos;
    private double? mouseX;

    public GraficaTiempo(double alto)
    {
        Height = alto;
        ClipToBounds = true;
    }

    public DatosGraficaTiempo? Datos
    {
        get => datos;
        set
        {
            datos = value;
            InvalidateVisual();
        }
    }

    private static readonly Dictionary<string, IBrush> Pinceles = new();

    private static IBrush Pincel(string hex)
    {
        if (!Pinceles.TryGetValue(hex, out var p)) Pinceles[hex] = p = new SolidColorBrush(Color.Parse(hex)).ToImmutable();
        return p;
    }

    private static FormattedText Texto(string texto, double tamano, string color, FontWeight? peso = null) =>
        new(texto, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, peso ?? FontWeight.Normal), tamano, Pincel(color));

    private static string Numero(double v) => v.ToString(Math.Abs(v) < 10 ? "0.##" : "0.#", CultureInfo.InvariantCulture);

    private double Derecha => datos?.Derecho != null ? 48 : 14;

    private Rect Area => new(Izquierda, Arriba,
        Math.Max(Bounds.Width - Izquierda - Derecha, 1), Math.Max(Bounds.Height - Arriba - Abajo, 1));

    private static double X(DateTime t, DatosGraficaTiempo d, Rect area) =>
        area.Left + (t - d.Desde).TotalSeconds / Math.Max((d.Hasta - d.Desde).TotalSeconds, 1) * area.Width;

    private static double Y(double v, EjeTiempoY eje, Rect area) =>
        area.Bottom - (v - eje.Min) / Math.Max(eje.Max - eje.Min, 1e-9) * area.Height;

    private EjeTiempoY EjeDe(SerieTiempo s) => s.EjeDerecho && datos!.Derecho != null ? datos.Derecho : datos!.Izquierdo;

    /// <summary>Tramos continuos de la serie: se corta si entre dos puntos hay un hueco mayor al esperado.</summary>
    private static IEnumerable<List<PuntoSerie>> Tramos(SerieTiempo s, TimeSpan hueco)
    {
        var tramo = new List<PuntoSerie>();
        foreach (var p in s.Puntos)
        {
            if (tramo.Count > 0)
            {
                var previo = tramo[^1];
                var permitido = TimeSpan.FromTicks(Math.Max(hueco.Ticks, (long)(TimeSpan.FromMinutes(previo.Minutos).Ticks * 2.5)));
                if (p.Hora - previo.Hora > permitido)
                {
                    yield return tramo;
                    tramo = new List<PuntoSerie>();
                }
            }
            tramo.Add(p);
        }
        if (tramo.Count > 0) yield return tramo;
    }

    /// <summary>Curva cúbica monótona (Fritsch–Butland): suaviza sin inventar picos ni valles entre puntos.</summary>
    private static void Curva(StreamGeometryContext ctx, IReadOnlyList<Point> p)
    {
        var n = p.Count;
        ctx.BeginFigure(p[0], false);
        if (n == 2)
        {
            ctx.LineTo(p[1]);
        }
        else
        {
            var d = new double[n - 1];
            for (var i = 0; i < n - 1; i++)
            {
                var dx = p[i + 1].X - p[i].X;
                d[i] = dx > 1e-6 ? (p[i + 1].Y - p[i].Y) / dx : 0;
            }
            var m = new double[n];
            m[0] = d[0];
            m[n - 1] = d[n - 2];
            for (var i = 1; i < n - 1; i++)
            {
                if (d[i - 1] * d[i] <= 0) { m[i] = 0; continue; }
                var h0 = p[i].X - p[i - 1].X;
                var h1 = p[i + 1].X - p[i].X;
                m[i] = 3 * (h0 + h1) / ((2 * h1 + h0) / d[i - 1] + (h1 + 2 * h0) / d[i]);
            }
            for (var i = 0; i < n - 1; i++)
            {
                var h = p[i + 1].X - p[i].X;
                ctx.CubicBezierTo(
                    new Point(p[i].X + h / 3, p[i].Y + m[i] * h / 3),
                    new Point(p[i + 1].X - h / 3, p[i + 1].Y - m[i + 1] * h / 3),
                    p[i + 1]);
            }
        }
        ctx.EndFigure(false);
    }

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        if (datos is not { } d) return;
        var area = Area;
        var rejilla = new Pen(Pincel("#E5E7EB"), 1, new DashStyle(new double[] { 3, 3 }, 0));
        var eje = new Pen(Pincel("#9CA3AF"), 1);

        // ---- Eje Y (izquierdo y, si hay UV visible, derecho) ----
        var izq = d.Izquierdo;
        var pasos = (int)Math.Round((izq.Max - izq.Min) / izq.Paso);
        for (var k = 0; k <= pasos; k++)
        {
            var v = izq.Min + k * izq.Paso;
            var y = Y(v, izq, area);
            context.DrawLine(rejilla, new Point(area.Left, y), new Point(area.Right, y));
            var t = Texto(Numero(v), 11, "#5A6C5A");
            context.DrawText(t, new Point(area.Left - t.Width - 6, y - t.Height / 2));
        }
        if (d.Derecho is { } der)
        {
            var pasosDer = (int)Math.Round((der.Max - der.Min) / der.Paso);
            for (var k = 0; k <= pasosDer; k++)
            {
                var v = der.Min + k * der.Paso;
                var t = Texto(Numero(v), 11, "#5A6C5A");
                context.DrawText(t, new Point(area.Right + 6, Y(v, der, area) - t.Height / 2));
            }
            context.DrawLine(eje, new Point(area.Right, area.Top), new Point(area.Right, area.Bottom));
            var td = Texto(der.Titulo, 11, "#5A6C5A", FontWeight.SemiBold);
            context.DrawText(td, new Point(Math.Max(Bounds.Width - td.Width - 2, 0), 2));
        }
        context.DrawText(Texto(izq.Titulo, 11, "#5A6C5A", FontWeight.SemiBold), new Point(2, 2));
        context.DrawLine(eje, new Point(area.Left, area.Top), new Point(area.Left, area.Bottom));
        context.DrawLine(eje, new Point(area.Left, area.Bottom), new Point(area.Right, area.Bottom));

        // ---- Eje X: marcas en horas "redondas"; si no caben, se salta de a 2, 3... ----
        var paso = d.PasoMarcas;
        var anchoEtiqueta = Texto(new DateTime(2000, 1, 1, 23, 59, 59).ToString(d.FormatoHora, CultureInfo.InvariantCulture), 11, "#5A6C5A").Width + 14;
        var pxPorPaso = paso.TotalSeconds / Math.Max((d.Hasta - d.Desde).TotalSeconds, 1) * area.Width;
        var salto = Math.Max(1, (int)Math.Ceiling(anchoEtiqueta / Math.Max(pxPorPaso, 1)));
        var pasoReal = TimeSpan.FromTicks(paso.Ticks * salto);
        var primera = new DateTime((d.Desde.Ticks + pasoReal.Ticks - 1) / pasoReal.Ticks * pasoReal.Ticks);
        for (var t = primera; t <= d.Hasta; t += pasoReal)
        {
            var x = X(t, d, area);
            context.DrawLine(eje, new Point(x, area.Bottom), new Point(x, area.Bottom + 4));
            var et = Texto(t.ToString(d.FormatoHora, CultureInfo.InvariantCulture), 11, "#5A6C5A");
            context.DrawText(et, new Point(Math.Clamp(x - et.Width / 2, 0, Math.Max(Bounds.Width - et.Width, 0)), area.Bottom + 6));
        }

        // ---- Límites del sensor (solo con un sensor elegido) ----
        void Limite(double? valor, string color, string nombre)
        {
            if (valor is not double v || v < izq.Min || v > izq.Max) return;
            var y = Y(v, izq, area);
            context.DrawLine(new Pen(Pincel(color), 1.2, new DashStyle(new double[] { 5, 4 }, 0)), new Point(area.Left, y), new Point(area.Right, y));
            var t = Texto($"{nombre} {Numero(v)}", 10, color);
            context.DrawText(t, new Point(area.Right - t.Width - 4, y - t.Height - 1));
        }
        Limite(d.LimiteMax, "#DC2626", "Máx");
        Limite(d.LimiteMin, "#3B82F6", "Mín");

        var hayPuntos = d.Series.Any(s => s.Puntos.Any(p => p.Hora >= d.Desde && p.Hora <= d.Hasta));
        if (!hayPuntos)
        {
            var msg = Texto(d.Series.Count == 0 ? "Todas las series están ocultas: actívalas en la leyenda." : d.MensajeVacio, 13, "#5A6C5A");
            context.DrawText(msg, new Point(area.Center.X - msg.Width / 2, area.Center.Y - msg.Height / 2));
            return;
        }

        // ---- Series ----
        using (context.PushClip(new Rect(area.Left, area.Top - 6, area.Width + 6, area.Height + 12)))
        {
            foreach (var s in d.Series)
            {
                var ejeY = EjeDe(s);
                var pen = new Pen(Pincel(s.Color), GrosorLinea, null, PenLineCap.Round, PenLineJoin.Round);
                var geometria = new StreamGeometry();
                var sueltos = new List<Point>();
                using (var ctx = geometria.Open())
                {
                    foreach (var tramo in Tramos(s, d.HuecoMaximo))
                    {
                        var puntos = tramo.Select(p => new Point(X(p.Hora, d, area), Math.Clamp(Y(p.Valor, ejeY, area), area.Top - 4, area.Bottom + 4))).ToList();
                        if (puntos.Count == 1) sueltos.Add(puntos[0]);
                        else Curva(ctx, puntos);
                    }
                }
                context.DrawGeometry(null, pen, geometria);
                // Una lectura aislada (sin vecinos) se ve como un punto pequeño, no desaparece.
                foreach (var p in sueltos) context.DrawEllipse(Pincel(s.Color), null, p, 2.5, 2.5);

                if (s.Puntos.Count > 0 && s.Puntos[^1] is var ultimo && ultimo.Hora >= d.Desde)
                    Marcador(context, s.Color, new Point(X(ultimo.Hora, d, area), Y(ultimo.Valor, ejeY, area)));
            }
        }

        // ---- Hover: línea vertical, marcadores y tooltip con los valores reales ----
        if (mouseX is not double mx) return;
        var objetivo = PuntoCercano(d, area, mx);
        if (objetivo is not DateTime hora) return;
        var xh = X(hora, d, area);
        context.DrawLine(new Pen(Pincel("#9CA3AF"), 1, new DashStyle(new double[] { 2, 2 }, 0)), new Point(xh, area.Top), new Point(xh, area.Bottom));

        var tolerancia = TimeSpan.FromTicks(Math.Max(d.HuecoMaximo.Ticks / 2, TimeSpan.FromSeconds(3).Ticks));
        var lineas = new List<FormattedText>();
        PuntoSerie? referencia = null;
        foreach (var s in d.Series)
        {
            if (Cercano(s, hora, tolerancia) is not PuntoSerie p) continue;
            referencia ??= p;
            Marcador(context, s.Color, new Point(X(p.Hora, d, area), Y(p.Valor, EjeDe(s), area)));
            lineas.Add(Texto($"{s.Nombre}: {Numero(Math.Round(p.Valor, 2))} {s.Unidad}".TrimEnd(), 12, s.Color, FontWeight.SemiBold));
        }
        if (referencia is not PuntoSerie r) return;
        var titulo = r.Minutos > 0
            ? $"{r.Hora:HH:mm}–{r.Hora.AddMinutes(r.Minutos):HH:mm} · promedio"
            : r.Hora.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        lineas.Insert(0, Texto(titulo, 12, "#1A2E1A", FontWeight.Bold));

        var ancho = lineas.Max(l => l.Width) + 20;
        var alto = lineas.Sum(l => l.Height + 3) + 13;
        var izquierda = xh + 14 + ancho > area.Right ? xh - 14 - ancho : xh + 14;
        var caja = new Rect(Math.Max(izquierda, 0), area.Top + 4, ancho, alto);
        context.DrawRectangle(Brushes.White, new Pen(Pincel("#D1D5DB"), 1), caja, 6, 6, new BoxShadows(new BoxShadow { OffsetY = 2, Blur = 8, Color = Color.FromArgb(40, 0, 0, 0) }));
        var yy = caja.Top + 8;
        foreach (var l in lineas)
        {
            context.DrawText(l, new Point(caja.Left + 10, yy));
            yy += l.Height + 3;
        }
    }

    private static void Marcador(DrawingContext context, string color, Point p) =>
        context.DrawEllipse(Pincel(color), new Pen(Brushes.White, 2), p, 4.5, 4.5);

    /// <summary>Hora del punto (de cualquier serie visible) más cercano al mouse, si está a menos de 40 px.</summary>
    private static DateTime? PuntoCercano(DatosGraficaTiempo d, Rect area, double mx)
    {
        DateTime? mejor = null;
        var distancia = 40.0;
        foreach (var s in d.Series)
            foreach (var p in s.Puntos)
            {
                if (p.Hora < d.Desde || p.Hora > d.Hasta) continue;
                var dx = Math.Abs(X(p.Hora, d, area) - mx);
                if (dx < distancia)
                {
                    distancia = dx;
                    mejor = p.Hora;
                }
            }
        return mejor;
    }

    private static PuntoSerie? Cercano(SerieTiempo s, DateTime hora, TimeSpan tolerancia)
    {
        PuntoSerie? mejor = null;
        var menor = tolerancia;
        foreach (var p in s.Puntos)
        {
            var dt = (p.Hora - hora).Duration();
            if (dt <= menor)
            {
                menor = dt;
                mejor = p;
            }
        }
        return mejor;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        mouseX = e.GetPosition(this).X;
        InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        mouseX = null;
        InvalidateVisual();
    }
}
