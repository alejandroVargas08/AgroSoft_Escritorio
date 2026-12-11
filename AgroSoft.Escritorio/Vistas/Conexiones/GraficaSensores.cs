using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Conexiones;

public record SerieSensor(string Nombre, string Color, double?[] Valores, bool EjeDerecho, string Unidad);

public class GraficaSensores : Control
{
    private const double Izquierda = 40;
    private const double Arriba = 12;
    private const double Abajo = 26;

    private readonly string[] etiquetas;
    private readonly List<SerieSensor> series;
    private readonly double? minimo;
    private readonly double? maximo;
    private readonly bool limitesDerecha;
    private readonly int? marcador;
    private readonly string marcadorTexto;
    private int? sobre;

    public GraficaSensores(string[] etiquetas, List<SerieSensor> series, double alto,
        double? minimo = null, double? maximo = null, bool limitesDerecha = false, int? marcador = null, string marcadorTexto = "")
    {
        this.etiquetas = etiquetas;
        this.series = series;
        this.minimo = minimo;
        this.maximo = maximo;
        this.limitesDerecha = limitesDerecha;
        this.marcador = marcador;
        this.marcadorTexto = marcadorTexto;
        Height = alto;
        ClipToBounds = true;
    }

    private bool HayDerecha => series.Any(s => s.EjeDerecho);

    private double Derecha => HayDerecha ? 48 : 12;

    private Rect Area => new(Izquierda, Arriba,
        Math.Max(Bounds.Width - Izquierda - Derecha, 1), Math.Max(Bounds.Height - Arriba - Abajo, 1));

    private static IBrush Pincel(string hex) => new SolidColorBrush(Color.Parse(AgroSoft.Escritorio.Plataforma.Tema.Tinta(hex)));

    private static FormattedText Texto(string texto, double tamano, string color, FontWeight? peso = null) =>
        new(texto, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, peso ?? FontWeight.Normal), tamano, Pincel(color));

    private static double Tope(double valor)
    {
        if (valor <= 0) return 4;
        var bruto = valor / 4;
        var potencia = Math.Pow(10, Math.Floor(Math.Log10(bruto)));
        var normal = bruto / potencia;
        var paso = (normal <= 1 ? 1 : normal <= 2 ? 2 : normal <= 2.5 ? 2.5 : normal <= 5 ? 5 : 10) * potencia;
        return Math.Ceiling(valor / paso) * paso;
    }

    private double TopeEje(bool derecha)
    {
        var valores = series.Where(s => s.EjeDerecho == derecha).SelectMany(s => s.Valores).Where(v => v.HasValue).Select(v => v!.Value).ToList();
        var mayor = valores.Count == 0 ? 0 : valores.Max();
        if (limitesDerecha == derecha && maximo is double m) mayor = Math.Max(mayor, m);
        if (!derecha && mayor <= 100) return 100;
        return Tope(mayor * 1.1);
    }

    private static string Compacto(double v) =>
        v >= 1000 ? (v / 1000).ToString("0.#", CultureInfo.InvariantCulture) + "k" : v.ToString("0.##", CultureInfo.InvariantCulture);

    private double X(int i, Rect area) =>
        etiquetas.Length <= 1 ? area.Left + area.Width / 2 : area.Left + i * area.Width / (etiquetas.Length - 1);

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        var area = Area;
        var topeIzq = TopeEje(false);
        var topeDer = HayDerecha ? TopeEje(true) : 1;
        var rejilla = new Pen(Pincel("#E5E7EB"), 1, new DashStyle(new double[] { 3, 3 }, 0));
        var eje = new Pen(Pincel("#9CA3AF"), 1);

        for (var k = 0; k <= 4; k++)
        {
            var y = area.Bottom - k / 4.0 * area.Height;
            context.DrawLine(rejilla, new Point(area.Left, y), new Point(area.Right, y));
            var izq = Texto(Compacto(topeIzq * k / 4), 11, "#5A6C5A");
            context.DrawText(izq, new Point(area.Left - izq.Width - 6, y - izq.Height / 2));
            if (HayDerecha)
            {
                var der = Texto(Compacto(topeDer * k / 4), 11, "#5A6C5A");
                context.DrawText(der, new Point(area.Right + 6, y - der.Height / 2));
            }
        }
        context.DrawLine(eje, new Point(area.Left, area.Top), new Point(area.Left, area.Bottom));
        context.DrawLine(eje, new Point(area.Left, area.Bottom), new Point(area.Right, area.Bottom));
        if (HayDerecha) context.DrawLine(eje, new Point(area.Right, area.Top), new Point(area.Right, area.Bottom));

        if (etiquetas.Length == 0) return;

        var salto = 1;
        var anchoEtiqueta = etiquetas.Max(e => Texto(e, 11, "#5A6C5A").Width) + 12;
        while (etiquetas.Length > 1 && area.Width / (etiquetas.Length - 1) * salto < anchoEtiqueta) salto++;
        for (var i = 0; i < etiquetas.Length; i += salto)
        {
            var t = Texto(etiquetas[i], 11, "#5A6C5A");
            var x = Math.Clamp(X(i, area) - t.Width / 2, 0, Math.Max(Bounds.Width - t.Width, 0));
            context.DrawText(t, new Point(x, area.Bottom + 6));
        }

        double Y(double valor, bool derecha) => area.Bottom - Math.Clamp(valor / (derecha ? topeDer : topeIzq), 0, 1.05) * area.Height;

        void Limite(double? valor, string color, string nombre)
        {
            if (valor is not double v) return;
            var y = Y(v, limitesDerecha);
            context.DrawLine(new Pen(Pincel(color), 1.2, new DashStyle(new double[] { 5, 4 }, 0)), new Point(area.Left, y), new Point(area.Right, y));
            var t = Texto(nombre, 10, color);
            context.DrawText(t, new Point(area.Left + area.Width / 2 - t.Width / 2, y - t.Height - 1));
        }
        Limite(maximo, "#DC2626", "Máx");
        Limite(minimo, "#3B82F6", "Mín");

        if (marcador is int m && m >= 0 && m < etiquetas.Length)
        {
            var x = X(m, area);
            context.DrawLine(new Pen(Pincel("#DC2626"), 1.2, new DashStyle(new double[] { 4, 3 }, 0)), new Point(x, area.Top), new Point(x, area.Bottom));
            if (marcadorTexto.Length > 0)
            {
                var t = Texto(marcadorTexto, 10, "#5A6C5A");
                context.DrawText(t, new Point(x - t.Width / 2, area.Top + area.Height / 2));
            }
        }

        foreach (var serie in series)
        {
            var pen = new Pen(Pincel(serie.Color), 2.2, null, PenLineCap.Round, PenLineJoin.Round);
            var geometria = new StreamGeometry();
            using (var ctx = geometria.Open())
            {
                var abierta = false;
                for (var i = 0; i < serie.Valores.Length && i < etiquetas.Length; i++)
                {
                    if (serie.Valores[i] is not double v)
                    {
                        if (abierta) ctx.EndFigure(false);
                        abierta = false;
                        continue;
                    }
                    var p = new Point(X(i, area), Y(v, serie.EjeDerecho));
                    if (!abierta)
                    {
                        ctx.BeginFigure(p, false);
                        abierta = true;
                    }
                    else ctx.LineTo(p);
                }
                if (abierta) ctx.EndFigure(false);
            }
            context.DrawGeometry(null, pen, geometria);

            var puntos = serie.Valores.Count(v => v.HasValue);
            for (var i = 0; i < serie.Valores.Length && i < etiquetas.Length; i++)
            {
                if (serie.Valores[i] is not double v) continue;
                var aislado = (i == 0 || serie.Valores[i - 1] == null) && (i == serie.Valores.Length - 1 || serie.Valores[i + 1] == null);
                if (puntos <= 24 || aislado || sobre == i || marcador == i)
                    context.DrawEllipse(AgroSoft.Escritorio.Vistas.Drones.UiDron.C("#FFFFFF"), new Pen(Pincel(serie.Color), 2), new Point(X(i, area), Y(v, serie.EjeDerecho)), 3.5, 3.5);
            }
        }

        if (sobre is int s && s < etiquetas.Length)
        {
            var x = X(s, area);
            context.DrawLine(new Pen(Pincel("#D1D5DB"), 1), new Point(x, area.Top), new Point(x, area.Bottom));
            var lineas = new List<FormattedText> { Texto(etiquetas[s], 12, "#1A2E1A", FontWeight.SemiBold) };
            foreach (var serie in series)
            {
                if (s < serie.Valores.Length && serie.Valores[s] is double v)
                    lineas.Add(Texto($"{serie.Nombre} : {v.ToString("0.##", CultureInfo.InvariantCulture)} {serie.Unidad}".TrimEnd(), 12, serie.Color));
            }
            if (lineas.Count == 1) lineas.Add(Texto("Sin lecturas", 12, "#5A6C5A"));
            var ancho = lineas.Max(l => l.Width) + 20;
            var alto = lineas.Sum(l => l.Height + 4) + 12;
            var izquierda = x + 12 + ancho > Bounds.Width ? x - 12 - ancho : x + 12;
            var caja = new Rect(izquierda, area.Top + 8, ancho, alto);
            context.DrawRectangle(AgroSoft.Escritorio.Vistas.Drones.UiDron.C("#FFFFFF"), new Pen(Pincel("#E5E7EB"), 1), caja, 6, 6);
            var y = caja.Top + 8;
            foreach (var l in lineas)
            {
                context.DrawText(l, new Point(caja.Left + 10, y));
                y += l.Height + 4;
            }
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (etiquetas.Length == 0) return;
        var area = Area;
        var x = e.GetPosition(this).X;
        var indice = etiquetas.Length <= 1 ? 0 : (int)Math.Round((x - area.Left) / area.Width * (etiquetas.Length - 1));
        indice = Math.Clamp(indice, 0, etiquetas.Length - 1);
        if (indice == sobre) return;
        sobre = indice;
        InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        sobre = null;
        InvalidateVisual();
    }
}

public class DonaSensores : Control
{
    private readonly (double Valor, string Color)[] partes;
    private readonly int total;

    public DonaSensores(int conectados, int desconectados, int alerta, double tamano = 180)
    {
        partes = new (double, string)[] { (conectados, "#2E9E4F"), (desconectados, "#9CA3AF"), (alerta, "#C8102E") };
        total = conectados + desconectados + alerta;
        Width = tamano;
        Height = tamano;
    }

    private static IBrush Pincel(string hex) => new SolidColorBrush(Color.Parse(AgroSoft.Escritorio.Plataforma.Tema.Tinta(hex)));

    public override void Render(DrawingContext context)
    {
        var grosor = Bounds.Width * 0.16;
        var radio = Math.Min(Bounds.Width, Bounds.Height) / 2 - grosor / 2;
        var centro = new Point(Bounds.Width / 2, Bounds.Height / 2);

        if (total == 0)
        {
            context.DrawEllipse(null, new Pen(Pincel("#E8F0E6"), grosor), centro, radio, radio);
        }
        else
        {
            var visibles = partes.Count(p => p.Valor > 0);
            var hueco = visibles > 1 ? 2.0 : 0;
            var inicio = -90.0;
            foreach (var (valor, color) in partes)
            {
                if (valor <= 0) continue;
                var barrido = valor / total * 360;
                if (barrido >= 359.9)
                {
                    context.DrawEllipse(null, new Pen(Pincel(color), grosor), centro, radio, radio);
                    break;
                }
                var desde = inicio + hueco / 2;
                var hasta = inicio + barrido - hueco / 2;
                if (hasta > desde)
                {
                    var g = new StreamGeometry();
                    using (var ctx = g.Open())
                    {
                        ctx.BeginFigure(Punto(centro, radio, desde), false);
                        ctx.ArcTo(Punto(centro, radio, hasta), new Size(radio, radio), 0, hasta - desde > 180, SweepDirection.Clockwise);
                        ctx.EndFigure(false);
                    }
                    context.DrawGeometry(null, new Pen(Pincel(color), grosor), g);
                }
                inicio += barrido;
            }
        }

        var numero = new FormattedText(total.ToString(CultureInfo.InvariantCulture), CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold), 26, Pincel("#1A2E1A"));
        var texto = new FormattedText(total == 1 ? "sensor" : "sensores", CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default), 12, Pincel("#5A6C5A"));
        context.DrawText(numero, new Point(centro.X - numero.Width / 2, centro.Y - numero.Height + 4));
        context.DrawText(texto, new Point(centro.X - texto.Width / 2, centro.Y + 4));
    }

    private static Point Punto(Point centro, double radio, double grados)
    {
        var r = grados * Math.PI / 180;
        return new Point(centro.X + radio * Math.Cos(r), centro.Y + radio * Math.Sin(r));
    }
}
