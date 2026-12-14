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
    private const double ArribaBase = 12;
    private const double Abajo = 26;

    private readonly string[] etiquetas;
    private readonly List<SerieSensor> series;
    private readonly double? minimo;
    private readonly double? maximo;
    private readonly bool limitesDerecha;
    private readonly int? marcador;
    private readonly string marcadorTexto;
    private int? sobre;

    /// <summary>Barras agrupadas (una por serie) en lugar de líneas.</summary>
    public bool Barras { get; init; }

    /// <summary>Unidad o título del eje izquierdo/derecho (p. ej. "°C · %" o "Índice UV").</summary>
    public string? TituloIzquierdo { get; init; }
    public string? TituloDerecho { get; init; }

    /// <summary>Si el eje izquierdo es de porcentaje: con valores ≤ 100 se fija en 0–100.</summary>
    public bool EscalaPorcentaje { get; init; } = true;

    /// <summary>Índices de <c>etiquetas</c> que se rotulan en el eje X (null: se reparten solos).</summary>
    public int[]? Marcas { get; init; }

    /// <summary>Título largo de cada punto para el tooltip (null: se usa la etiqueta del eje).</summary>
    public string[]? TitulosTooltip { get; init; }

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

    private double Arriba => ArribaBase + (TituloIzquierdo != null || TituloDerecho != null ? 14 : 0);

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
        if (!derecha && EscalaPorcentaje && mayor <= 100) return 100;
        return Tope(mayor * 1.1);
    }

    private static string Compacto(double v) =>
        v >= 1000 ? (v / 1000).ToString("0.#", CultureInfo.InvariantCulture) + "k" : v.ToString("0.##", CultureInfo.InvariantCulture);

    private double X(int i, Rect area) =>
        Barras ? area.Left + (i + 0.5) * area.Width / Math.Max(etiquetas.Length, 1)
        : etiquetas.Length <= 1 ? area.Left + area.Width / 2 : area.Left + i * area.Width / (etiquetas.Length - 1);

    private int Indice(double x, Rect area)
    {
        if (etiquetas.Length <= 1) return 0;
        var i = Barras
            ? (int)Math.Floor((x - area.Left) / area.Width * etiquetas.Length)
            : (int)Math.Round((x - area.Left) / area.Width * (etiquetas.Length - 1));
        return Math.Clamp(i, 0, etiquetas.Length - 1);
    }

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
        if (TituloIzquierdo is { Length: > 0 } ti)
            context.DrawText(Texto(ti, 11, "#5A6C5A", FontWeight.SemiBold), new Point(2, 0));
        if (HayDerecha && TituloDerecho is { Length: > 0 } td)
        {
            var t = Texto(td, 11, "#5A6C5A", FontWeight.SemiBold);
            context.DrawText(t, new Point(Math.Max(Bounds.Width - t.Width - 2, 0), 0));
        }

        if (etiquetas.Length == 0) return;

        var anchoEtiqueta = etiquetas.Max(e => Texto(e, 11, "#5A6C5A").Width) + 12;
        IEnumerable<int> rotulos;
        if (Marcas != null)
        {
            var elegidos = new List<int>();
            foreach (var i in Marcas.Where(i => i >= 0 && i < etiquetas.Length))
                if (elegidos.Count == 0 || X(i, area) - X(elegidos[^1], area) >= anchoEtiqueta) elegidos.Add(i);
            rotulos = elegidos;
        }
        else
        {
            var salto = 1;
            var hueco = area.Width / Math.Max(Barras ? etiquetas.Length : etiquetas.Length - 1, 1);
            while (etiquetas.Length > 1 && hueco * salto < anchoEtiqueta) salto++;
            rotulos = Enumerable.Range(0, (etiquetas.Length + salto - 1) / salto).Select(k => k * salto);
        }
        foreach (var i in rotulos)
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

        if (Barras)
        {
            var banda = area.Width / Math.Max(etiquetas.Length, 1);
            var grupo = banda * 0.7;
            var ancho = grupo / Math.Max(series.Count, 1);
            for (var k = 0; k < series.Count; k++)
            {
                var serie = series[k];
                var relleno = Pincel(serie.Color);
                for (var i = 0; i < serie.Valores.Length && i < etiquetas.Length; i++)
                {
                    if (serie.Valores[i] is not double v) continue;
                    var izq = X(i, area) - grupo / 2 + k * ancho;
                    var y = Y(v, serie.EjeDerecho);
                    var opacidad = sobre is int si && si != i ? 0.55 : 1;
                    using (context.PushOpacity(opacidad))
                        context.DrawRectangle(relleno, null, new Rect(izq + 1, y, Math.Max(ancho - 2, 1), Math.Max(area.Bottom - y, 1)), 2, 2);
                }
            }
        }

        foreach (var serie in Barras ? new List<SerieSensor>() : series)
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
            if (!Barras) context.DrawLine(new Pen(Pincel("#D1D5DB"), 1), new Point(x, area.Top), new Point(x, area.Bottom));
            var titulo = TitulosTooltip != null && s < TitulosTooltip.Length ? TitulosTooltip[s] : etiquetas[s];
            var lineas = new List<FormattedText> { Texto(titulo, 12, "#1A2E1A", FontWeight.SemiBold) };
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
        var indice = Indice(e.GetPosition(this).X, Area);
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

/// <summary>
/// Dona de estado de sensores. Tramos (índices): 0 conectados sin alerta, 1 con alerta, 2 desconectados.
/// Al pasar el mouse resalta el tramo y muestra un tooltip; al hacer clic avisa con <see cref="TramoClic"/>.
/// </summary>
public class DonaSensores : Control
{
    private readonly (double Valor, string Color)[] partes;
    private readonly int total;
    private int? sobre;
    private int? resaltado;
    private int? seleccionado;

    public const string ColorNormal = "#2E9E4F";
    public const string ColorDesconectado = "#9CA3AF";
    public const string ColorAlerta = "#C8102E";

    public const int Normales = 0;
    public const int ConAlerta = 1;
    public const int Desconectados = 2;

    /// <summary>Nombre de cada grupo, en el orden de los tramos.</summary>
    public static readonly string[] NombresGrupo = { "Conectados sin alerta", "Conectados con alerta", "Desconectados" };
    public static readonly string[] ColoresGrupo = { ColorNormal, ColorAlerta, ColorDesconectado };

    /// <summary>Clic en un tramo (índice del grupo).</summary>
    public event Action<int>? TramoClic;

    /// <param name="normales">Conectados sin alerta.</param>
    /// <param name="desconectados">Sensores fuera de línea.</param>
    /// <param name="alerta">Conectados con alerta.</param>
    public DonaSensores(int normales, int desconectados, int alerta, double tamano = 180)
    {
        partes = new (double, string)[] { (normales, ColorNormal), (alerta, ColorAlerta), (desconectados, ColorDesconectado) };
        total = normales + desconectados + alerta;
        Width = tamano;
        Height = tamano;
        ToolTip.SetShowDelay(this, 0);
    }

    /// <summary>Tramo resaltado desde fuera (p. ej. al pasar el mouse por la leyenda).</summary>
    public int? Resaltado
    {
        get => resaltado;
        set { resaltado = value; InvalidateVisual(); }
    }

    /// <summary>Grupo cuyo panel de detalle está abierto: queda resaltado.</summary>
    public int? Seleccionado
    {
        get => seleccionado;
        set { seleccionado = value; InvalidateVisual(); }
    }

    public int Cantidad(int grupo) => (int)partes[grupo].Valor;

    private static IBrush Pincel(string hex, double opacidad = 1)
    {
        var c = Color.Parse(hex);
        return new SolidColorBrush(opacidad >= 1 ? c : Color.FromArgb((byte)(255 * opacidad), c.R, c.G, c.B));
    }

    private double Grosor => Bounds.Width * 0.16;
    private double Radio => Math.Min(Bounds.Width, Bounds.Height) / 2 - Grosor / 2;
    private Point Centro => new(Bounds.Width / 2, Bounds.Height / 2);

    public override void Render(DrawingContext context)
    {
        var grosor = Grosor;
        var radio = Radio;
        var centro = Centro;
        var activo = sobre ?? resaltado ?? seleccionado;

        if (total == 0)
        {
            context.DrawEllipse(null, new Pen(Pincel("#E8F0E6"), grosor), centro, radio, radio);
        }
        else
        {
            var visibles = partes.Count(p => p.Valor > 0);
            var hueco = visibles > 1 ? 2.0 : 0;
            var inicio = -90.0;
            for (var i = 0; i < partes.Length; i++)
            {
                var (valor, color) = partes[i];
                if (valor <= 0) continue;
                // El tramo activo se dibuja más grueso; los demás se atenúan.
                var pen = activo == null || activo == i
                    ? new Pen(Pincel(color), activo == i ? grosor + 8 : grosor)
                    : new Pen(Pincel(color, 0.35), grosor);
                var barrido = valor / total * 360;
                if (barrido >= 359.9)
                {
                    context.DrawEllipse(null, pen, centro, radio, radio);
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
                    context.DrawGeometry(null, pen, g);
                }
                inicio += barrido;
            }
        }

        // Al pasar el mouse, el centro muestra la cantidad del grupo; si no, el total.
        var (cifra, etiqueta, colorCifra) = sobre is int s
            ? (Cantidad(s), s switch { Normales => "sin alerta", ConAlerta => "con alerta", _ => "desconectados" }, partes[s].Color)
            : (total, total == 1 ? "sensor" : "sensores", "#1A2E1A");
        var numero = new FormattedText(cifra.ToString(CultureInfo.InvariantCulture), CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold), 26, Pincel(colorCifra));
        var texto = new FormattedText(etiqueta, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default), 12, Pincel("#5A6C5A"));
        context.DrawText(numero, new Point(centro.X - numero.Width / 2, centro.Y - numero.Height + 4));
        context.DrawText(texto, new Point(centro.X - texto.Width / 2, centro.Y + 4));
    }

    /// <summary>Tramo bajo el punto, o null si está fuera del anillo.</summary>
    private int? TramoEn(Point p)
    {
        if (total == 0) return null;
        var dx = p.X - Centro.X;
        var dy = p.Y - Centro.Y;
        var distancia = Math.Sqrt(dx * dx + dy * dy);
        if (Math.Abs(distancia - Radio) > Grosor / 2 + 6) return null;
        // Ángulo medido en sentido horario desde las 12 en punto (donde empieza el primer tramo).
        var angulo = (Math.Atan2(dy, dx) * 180 / Math.PI + 90 + 360) % 360;
        var acumulado = 0.0;
        int? ultimo = null;
        for (var i = 0; i < partes.Length; i++)
        {
            if (partes[i].Valor <= 0) continue;
            acumulado += partes[i].Valor / total * 360;
            ultimo = i;
            if (angulo < acumulado) return i;
        }
        return ultimo;
    }

    private void ActualizarSobre(Point p)
    {
        var tramo = TramoEn(p);
        if (tramo == sobre) return;
        sobre = tramo;
        Cursor = tramo == null ? null : new Cursor(StandardCursorType.Hand);
        ToolTip.SetIsOpen(this, false);
        if (tramo is int t)
        {
            var n = Cantidad(t);
            ToolTip.SetTip(this, $"{NombresGrupo[t]}: {n} sensor{(n == 1 ? string.Empty : "es")} · clic para ver el detalle");
            ToolTip.SetIsOpen(this, true);
        }
        else ToolTip.SetTip(this, null);
        InvalidateVisual();
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        ActualizarSobre(e.GetPosition(this));
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        ActualizarSobre(e.GetPosition(this));
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        sobre = null;
        Cursor = null;
        ToolTip.SetIsOpen(this, false);
        ToolTip.SetTip(this, null);
        InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.InitialPressMouseButton != MouseButton.Left) return;
        if (TramoEn(e.GetPosition(this)) is int t) TramoClic?.Invoke(t);
    }

    private static Point Punto(Point centro, double radio, double grados)
    {
        var r = grados * Math.PI / 180;
        return new Point(centro.X + radio * Math.Cos(r), centro.Y + radio * Math.Sin(r));
    }
}
