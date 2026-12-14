using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Inicio;

public record SerieGrafica(string Nombre, string Color, IReadOnlyList<double> Valores);

public class Grafica : Control
{
    private const double MargenIzquierdo = 44;
    private const double MargenDerecho = 8;
    private const double MargenSuperior = 8;
    private const double MargenInferior = 24;

    private readonly IReadOnlyList<string> etiquetas;
    private readonly IReadOnlyList<SerieGrafica> series;
    private readonly bool esArea;
    private readonly Func<double, string> formatoEje;
    private readonly Func<double, string> formatoValor;
    private readonly double tamanoEjeX;
    private int? indiceSobre;

    public Grafica(IReadOnlyList<string> etiquetas, IReadOnlyList<SerieGrafica> series, bool esArea, double alto,
        Func<double, string>? formatoEje = null, Func<double, string>? formatoValor = null, double tamanoEjeX = 12)
    {
        this.etiquetas = etiquetas;
        this.series = series;
        this.esArea = esArea;
        this.formatoEje = formatoEje ?? (v => v.ToString("0.##", CultureInfo.InvariantCulture));
        this.formatoValor = formatoValor ?? this.formatoEje;
        this.tamanoEjeX = tamanoEjeX;
        Height = alto;
        ClipToBounds = true;
    }

    private static IBrush Pincel(string hex, double opacidad = 1) => new SolidColorBrush(Color.Parse(AgroSoft.Escritorio.Plataforma.Tema.Tinta(hex)), opacidad);

    private static FormattedText Texto(string texto, double tamano, string color = "#5A6C5A", FontWeight? peso = null) =>
        new(texto, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, peso ?? FontWeight.Normal), tamano, Pincel(color));

    private (double Maximo, double Paso) Escala()
    {
        var maximo = series.SelectMany(s => s.Valores).DefaultIfEmpty(0).Max();
        if (maximo <= 0) return (4, 1);
        var bruto = maximo / 4;
        var potencia = Math.Pow(10, Math.Floor(Math.Log10(bruto)));
        var normal = bruto / potencia;
        var paso = (normal <= 1 ? 1 : normal <= 2 ? 2 : normal <= 2.5 ? 2.5 : normal <= 5 ? 5 : 10) * potencia;
        if (!esArea && paso < 1) paso = 1;
        return (Math.Ceiling(maximo / paso) * paso, paso);
    }

    private Rect Area => new(MargenIzquierdo, MargenSuperior,
        Math.Max(Bounds.Width - MargenIzquierdo - MargenDerecho, 1), Math.Max(Bounds.Height - MargenSuperior - MargenInferior, 1));

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        var n = etiquetas.Count;
        if (n == 0) return;
        var area = Area;
        var (maximo, paso) = Escala();
        var rejilla = new Pen(Pincel("#E8F0E6"), 1, new DashStyle(new double[] { 3, 3 }, 0));
        var eje = new Pen(Pincel("#9CA3AF"), 1);

        for (var v = 0.0; v <= maximo + paso / 2; v += paso)
        {
            var y = area.Bottom - v / maximo * area.Height;
            context.DrawLine(rejilla, new Point(area.Left, y), new Point(area.Right, y));
            var t = Texto(formatoEje(v), 12, "#666666");
            context.DrawText(t, new Point(area.Left - t.Width - 6, y - t.Height / 2));
        }

        var ancho = area.Width / n;
        for (var i = 0; i < n; i++)
        {
            var x = esArea ? area.Left + (n == 1 ? area.Width / 2 : i * area.Width / (n - 1)) : area.Left + ancho * (i + 0.5);
            context.DrawLine(rejilla, new Point(x, area.Top), new Point(x, area.Bottom));
            var t = Texto(etiquetas[i], tamanoEjeX, "#666666");
            var tx = Math.Clamp(x - t.Width / 2, 0, Math.Max(Bounds.Width - t.Width, 0));
            context.DrawText(t, new Point(tx, area.Bottom + 6));
        }
        context.DrawLine(eje, new Point(area.Left, area.Top), new Point(area.Left, area.Bottom));
        context.DrawLine(eje, new Point(area.Left, area.Bottom), new Point(area.Right, area.Bottom));

        if (indiceSobre is int sobre && !esArea)
        {
            context.FillRectangle(Pincel("#CCCCCC", 0.35), new Rect(area.Left + ancho * sobre, area.Top, ancho, area.Height));
        }

        if (esArea) DibujarAreas(context, area, maximo, n);
        else DibujarBarras(context, area, maximo, n, ancho);

        if (indiceSobre is int indice) DibujarDetalle(context, area, indice, ancho, n);
    }

    private void DibujarBarras(DrawingContext context, Rect area, double maximo, int n, double ancho)
    {
        var grupo = ancho * 0.8;
        var separacion = 4.0;
        var barra = Math.Max((grupo - separacion * (series.Count - 1)) / series.Count, 1);
        for (var i = 0; i < n; i++)
        {
            var inicio = area.Left + ancho * i + (ancho - grupo) / 2;
            for (var s = 0; s < series.Count; s++)
            {
                var valor = i < series[s].Valores.Count ? series[s].Valores[i] : 0;
                if (valor <= 0) continue;
                var alto = valor / maximo * area.Height;
                var rect = new Rect(inicio + s * (barra + separacion), area.Bottom - alto, barra, alto);
                var geometria = new StreamGeometry();
                using (var ctx = geometria.Open())
                {
                    var r = Math.Min(3, Math.Min(barra / 2, alto));
                    ctx.BeginFigure(new Point(rect.Left, rect.Bottom), true);
                    ctx.LineTo(new Point(rect.Left, rect.Top + r));
                    ctx.ArcTo(new Point(rect.Left + r, rect.Top), new Size(r, r), 0, false, SweepDirection.Clockwise);
                    ctx.LineTo(new Point(rect.Right - r, rect.Top));
                    ctx.ArcTo(new Point(rect.Right, rect.Top + r), new Size(r, r), 0, false, SweepDirection.Clockwise);
                    ctx.LineTo(new Point(rect.Right, rect.Bottom));
                    ctx.EndFigure(true);
                }
                context.DrawGeometry(Pincel(series[s].Color), null, geometria);
            }
        }
    }

    private void DibujarAreas(DrawingContext context, Rect area, double maximo, int n)
    {
        foreach (var serie in series)
        {
            var puntos = new List<Point>();
            for (var i = 0; i < n; i++)
            {
                var valor = i < serie.Valores.Count ? serie.Valores[i] : 0;
                var x = area.Left + (n == 1 ? area.Width / 2 : i * area.Width / (n - 1));
                puntos.Add(new Point(x, area.Bottom - valor / maximo * area.Height));
            }
            var relleno = new StreamGeometry();
            using (var ctx = relleno.Open())
            {
                ctx.BeginFigure(new Point(puntos[0].X, area.Bottom), true);
                Curva(ctx, puntos, true);
                ctx.LineTo(new Point(puntos[^1].X, area.Bottom));
                ctx.EndFigure(true);
            }
            context.DrawGeometry(Pincel(serie.Color, 0.125), null, relleno);
            var linea = new StreamGeometry();
            using (var ctx = linea.Open())
            {
                ctx.BeginFigure(puntos[0], false);
                Curva(ctx, puntos, false);
                ctx.EndFigure(false);
            }
            context.DrawGeometry(null, new Pen(Pincel(serie.Color), 1), linea);
        }
    }

    private static void Curva(StreamGeometryContext ctx, IReadOnlyList<Point> p, bool desdeBase)
    {
        if (desdeBase) ctx.LineTo(p[0]);
        for (var i = 0; i < p.Count - 1; i++)
        {
            var p0 = i > 0 ? p[i - 1] : p[i];
            var p3 = i + 2 < p.Count ? p[i + 2] : p[i + 1];
            var c1 = new Point(p[i].X + (p[i + 1].X - p0.X) / 6, p[i].Y + (p[i + 1].Y - p0.Y) / 6);
            var c2 = new Point(p[i + 1].X - (p3.X - p[i].X) / 6, p[i + 1].Y - (p3.Y - p[i].Y) / 6);
            ctx.CubicBezierTo(c1, c2, p[i + 1]);
        }
    }

    private void DibujarDetalle(DrawingContext context, Rect area, int indice, double ancho, int n)
    {
        var lineas = new List<FormattedText> { Texto(etiquetas[indice], 13, "#1A2E1A") };
        foreach (var s in series)
        {
            var valor = indice < s.Valores.Count ? s.Valores[indice] : 0;
            lineas.Add(Texto($"{s.Nombre} : {formatoValor(valor)}", 13, s.Color));
        }
        var anchoCaja = lineas.Max(l => l.Width) + 20;
        var altoCaja = lineas.Sum(l => l.Height + 4) + 16;
        var x = esArea ? area.Left + (n == 1 ? area.Width / 2 : indice * area.Width / (n - 1)) : area.Left + ancho * (indice + 0.5);
        if (esArea)
        {
            context.DrawLine(new Pen(Pincel("#CCCCCC"), 1), new Point(x, area.Top), new Point(x, area.Bottom));
        }
        var cx = x + 12 + anchoCaja > Bounds.Width ? x - 12 - anchoCaja : x + 12;
        var cy = area.Top + 4;
        context.DrawRectangle(AgroSoft.Escritorio.Vistas.Drones.UiDron.C("#FFFFFF"), new Pen(Pincel("#CCCCCC"), 1), new Rect(cx, cy, anchoCaja, altoCaja));
        var y = cy + 8;
        foreach (var l in lineas)
        {
            context.DrawText(l, new Point(cx + 10, y));
            y += l.Height + 4;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var n = etiquetas.Count;
        if (n == 0) return;
        var p = e.GetPosition(this);
        var area = Area;
        int? nuevo = null;
        if (p.X >= area.Left && p.X <= area.Right && p.Y >= area.Top && p.Y <= area.Bottom)
        {
            nuevo = esArea
                ? (n == 1 ? 0 : (int)Math.Round((p.X - area.Left) / area.Width * (n - 1)))
                : Math.Clamp((int)((p.X - area.Left) / (area.Width / n)), 0, n - 1);
        }
        if (nuevo == indiceSobre) return;
        indiceSobre = nuevo;
        InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        indiceSobre = null;
        InvalidateVisual();
    }
}
