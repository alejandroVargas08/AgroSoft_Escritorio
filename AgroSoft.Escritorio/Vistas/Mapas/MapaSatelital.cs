using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using AgroSoft.Escritorio.Vistas.Drones;

namespace AgroSoft.Escritorio.Vistas.Mapas;

public class CapaPoligono
{
    public List<Punto> Vertices { get; init; } = new();
    public string Color { get; init; } = "#2D7A3E";
    public double Opacidad { get; init; } = 0.25;
    public double Grosor { get; init; } = 2;
    public int ZIndex { get; init; } = 1;
    public Action<Punto>? AlClic { get; init; }
}

public class CapaCirculo
{
    public Punto Centro { get; init; } = new();
    public double RadioM { get; init; } = 1.5;
    public string Color { get; init; } = "#F59E0B";
    public double Opacidad { get; init; } = 1;
    public bool Borde { get; init; } = true;
    public double MinimoPx { get; init; } = 4;
}

public class CapaLinea
{
    public List<List<Punto>> Lineas { get; init; } = new();
    public string Color { get; init; } = "#F59E0B";
    public double Grosor { get; init; } = 2;
    public double Opacidad { get; init; } = 1;
}

public class MapaSatelital : Control
{
    private const int Tamano = 256;
    private const double ZoomMinimo = 3;
    private const double ZoomMaximo = 20;
    private const int NivelMaximoTeselas = 19;
    private const string UrlImagenes = "https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{0}/{1}/{2}";
    private const string UrlEtiquetas = "https://server.arcgisonline.com/ArcGIS/rest/services/Reference/World_Boundaries_and_Places/MapServer/tile/{0}/{1}/{2}";

    private static readonly HttpClient Http = CrearCliente();
    private static readonly Dictionary<string, Bitmap> Teselas = new();
    private static readonly HashSet<string> Pendientes = new();
    private static readonly HashSet<string> Fallidas = new();

    private double lat = 2.2;
    private double lng = -75.6;
    private double zoom = 8;
    private List<Punto>? vistaPendiente;
    private double margenPendiente = 40;

    private Point? inicioPresion;
    private Point ultimaPosicion;
    private bool arrastrando;
    private int verticeArrastrado = -1;

    public List<CapaPoligono> Poligonos { get; } = new();
    public List<List<Punto>> Lineas { get; } = new();
    public string ColorLineas { get; set; } = "#F59E0B";
    public List<CapaCirculo> Circulos { get; } = new();
    public List<CapaLinea> Trazos { get; } = new();

    public List<Punto>? Editable { get; private set; }
    public string ColorEditable { get; set; } = "#FACC15";
    public event Action<List<Punto>>? EditableCambio;

    private Action<Punto>? alClicMapa;

    public Action<Punto>? AlClicMapa
    {
        get => alClicMapa;
        set
        {
            alClicMapa = value;
            Cursor = value != null ? new Cursor(StandardCursorType.Cross) : null;
        }
    }

    public MapaSatelital()
    {
        ClipToBounds = true;
        MinHeight = 200;
    }

    private static HttpClient CrearCliente()
    {
        var cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        cliente.DefaultRequestHeaders.UserAgent.ParseAdd("AgroSoft-Escritorio/1.0");
        return cliente;
    }

    public void FijarEditable(List<Punto>? vertices)
    {
        Editable = vertices?.Select(p => new Punto(p.Lat, p.Lng)).ToList();
        InvalidateVisual();
    }

    public void Refrescar() => InvalidateVisual();

    public void Centrar(Punto centro, double nivel)
    {
        lat = centro.Lat;
        lng = centro.Lng;
        zoom = Math.Clamp(nivel, ZoomMinimo, ZoomMaximo);
        InvalidateVisual();
    }

    public void AjustarVista(IReadOnlyList<Punto> puntos, double margen = 40)
    {
        if (puntos.Count == 0) return;
        if (Bounds.Width < 10 || Bounds.Height < 10)
        {
            vistaPendiente = puntos.ToList();
            margenPendiente = margen;
            return;
        }
        vistaPendiente = null;
        if (puntos.Count == 1)
        {
            Centrar(puntos[0], 18);
            return;
        }
        var norte = puntos.Max(p => p.Lat);
        var sur = puntos.Min(p => p.Lat);
        var este = puntos.Max(p => p.Lng);
        var oeste = puntos.Min(p => p.Lng);
        var (x1, y1) = Mundo(norte, oeste, 0);
        var (x2, y2) = Mundo(sur, este, 0);
        var ancho = Math.Max(Math.Abs(x2 - x1), 1e-9);
        var alto = Math.Max(Math.Abs(y2 - y1), 1e-9);
        var disponibleX = Math.Max(Bounds.Width - margen * 2, 50);
        var disponibleY = Math.Max(Bounds.Height - margen * 2, 50);
        var nivel = Math.Log2(Math.Min(disponibleX / ancho, disponibleY / alto));
        var (cx, cy) = ((x1 + x2) / 2, (y1 + y2) / 2);
        var centro = Geografico(cx, cy, 0);
        Centrar(centro, Math.Min(nivel, 19));
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        if (vistaPendiente != null) AjustarVista(vistaPendiente, margenPendiente);
    }

    private static (double X, double Y) Mundo(double latitud, double longitud, double nivel)
    {
        var escala = Tamano * Math.Pow(2, nivel);
        var x = (longitud + 180) / 360 * escala;
        var rad = Math.Clamp(latitud, -85.0511, 85.0511) * Math.PI / 180;
        var y = (1 - Math.Log(Math.Tan(rad) + 1 / Math.Cos(rad)) / Math.PI) / 2 * escala;
        return (x, y);
    }

    private static Punto Geografico(double x, double y, double nivel)
    {
        var escala = Tamano * Math.Pow(2, nivel);
        var longitud = x / escala * 360 - 180;
        var n = Math.PI - 2 * Math.PI * y / escala;
        var latitud = 180 / Math.PI * Math.Atan(Math.Sinh(n));
        return new Punto(latitud, longitud);
    }

    private Point APantalla(Punto p)
    {
        var (cx, cy) = Mundo(lat, lng, zoom);
        var (x, y) = Mundo(p.Lat, p.Lng, zoom);
        return new Point(x - cx + Bounds.Width / 2, y - cy + Bounds.Height / 2);
    }

    private Punto AGeografico(Point p)
    {
        var (cx, cy) = Mundo(lat, lng, zoom);
        return Geografico(cx + p.X - Bounds.Width / 2, cy + p.Y - Bounds.Height / 2, zoom);
    }

    private static IBrush Pincel(string hex, double opacidad = 1)
    {
        var color = Color.Parse(hex);
        return new SolidColorBrush(color, opacidad);
    }

    public override void Render(DrawingContext context)
    {
        var rect = new Rect(Bounds.Size);
        context.FillRectangle(Pincel("#1F2937"), rect);
        if (rect.Width < 1 || rect.Height < 1) return;

        DibujarTeselas(context, UrlImagenes, "img", true);
        DibujarTeselas(context, UrlEtiquetas, "lbl", false);

        foreach (var capa in Poligonos.Where(p => p.Vertices.Count >= 3).OrderBy(p => p.ZIndex))
        {
            var geometria = Geometria(capa.Vertices, true);
            context.DrawGeometry(Pincel(capa.Color, capa.Opacidad), new Pen(Pincel(capa.Color), capa.Grosor), geometria);
        }

        foreach (var trazo in Trazos)
        {
            var validas = trazo.Lineas.Where(l => l.Count >= 2).ToList();
            if (validas.Count == 0) continue;
            context.DrawGeometry(null, new Pen(Pincel(trazo.Color, trazo.Opacidad), trazo.Grosor, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), GeometriaVarias(validas));
        }

        foreach (var linea in Lineas.Where(l => l.Count >= 2))
        {
            context.DrawGeometry(null, new Pen(Pincel(ColorLineas), 2), Geometria(linea, false));
        }

        if (Circulos.Count > 0)
        {
            var metrosPorPixel = 156543.03392 * Math.Cos(lat * Math.PI / 180) / Math.Pow(2, zoom);
            foreach (var c in Circulos)
            {
                var radio = Math.Max(c.RadioM / metrosPorPixel, c.MinimoPx);
                context.DrawEllipse(Pincel(c.Color, c.Opacidad), c.Borde ? new Pen(Brushes.White, 1.5) : null, APantalla(c.Centro), radio, radio);
            }
        }

        if (Editable is { Count: >= 3 } editable)
        {
            context.DrawGeometry(Pincel(ColorEditable, 0.25), new Pen(Pincel(ColorEditable), 3), Geometria(editable, true));
            for (var i = 0; i < editable.Count; i++)
            {
                var a = APantalla(editable[i]);
                var b = APantalla(editable[(i + 1) % editable.Count]);
                context.DrawEllipse(new SolidColorBrush(Colors.White, 0.6), new Pen(Pincel(ColorEditable), 1), Medio(a, b), 4, 4);
            }
            foreach (var v in editable)
            {
                context.DrawEllipse(Brushes.White, new Pen(Pincel(ColorEditable), 2), APantalla(v), 6, 6);
            }
        }

        var texto = new FormattedText("Imágenes © Esri", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(FontFamily.Default), 10, Brushes.White);
        context.FillRectangle(new SolidColorBrush(Colors.Black, 0.45), new Rect(rect.Width - texto.Width - 10, rect.Height - texto.Height - 4, texto.Width + 8, texto.Height + 2));
        context.DrawText(texto, new Point(rect.Width - texto.Width - 6, rect.Height - texto.Height - 3));
    }

    private Geometry Geometria(IReadOnlyList<Punto> puntos, bool cerrar)
    {
        var geometria = new StreamGeometry();
        using (var ctx = geometria.Open())
        {
            ctx.BeginFigure(APantalla(puntos[0]), cerrar);
            for (var i = 1; i < puntos.Count; i++) ctx.LineTo(APantalla(puntos[i]));
            ctx.EndFigure(cerrar);
        }
        return geometria;
    }

    private Geometry GeometriaVarias(IReadOnlyList<List<Punto>> lineas)
    {
        var geometria = new StreamGeometry();
        using (var ctx = geometria.Open())
        {
            foreach (var puntos in lineas)
            {
                ctx.BeginFigure(APantalla(puntos[0]), false);
                for (var i = 1; i < puntos.Count; i++) ctx.LineTo(APantalla(puntos[i]));
                ctx.EndFigure(false);
            }
        }
        return geometria;
    }

    private void DibujarTeselas(DrawingContext context, string plantilla, string prefijo, bool usarPadres)
    {
        var nivel = (int)Math.Clamp(Math.Round(zoom), 0, NivelMaximoTeselas);
        var escala = Math.Pow(2, zoom - nivel);
        var tamano = Tamano * escala;
        var (cx, cy) = Mundo(lat, lng, zoom);
        var origenX = cx - Bounds.Width / 2;
        var origenY = cy - Bounds.Height / 2;
        var cantidad = 1 << nivel;

        var primeroX = (int)Math.Floor(origenX / tamano);
        var primeroY = (int)Math.Floor(origenY / tamano);
        var ultimoX = (int)Math.Floor((origenX + Bounds.Width) / tamano);
        var ultimoY = (int)Math.Floor((origenY + Bounds.Height) / tamano);

        for (var ty = Math.Max(primeroY, 0); ty <= Math.Min(ultimoY, cantidad - 1); ty++)
        {
            for (var tx = primeroX; tx <= ultimoX; tx++)
            {
                var txReal = ((tx % cantidad) + cantidad) % cantidad;
                var destino = new Rect(tx * tamano - origenX, ty * tamano - origenY, tamano + 0.5, tamano + 0.5);
                var clave = $"{prefijo}/{nivel}/{ty}/{txReal}";
                if (Teselas.TryGetValue(clave, out var bitmap))
                {
                    context.DrawImage(bitmap, new Rect(0, 0, Tamano, Tamano), destino);
                    continue;
                }
                Pedir(clave, string.Format(CultureInfo.InvariantCulture, plantilla, nivel, ty, txReal));
                if (!usarPadres) continue;
                for (var subir = 1; subir <= 4 && nivel - subir >= 0; subir++)
                {
                    var factor = 1 << subir;
                    var clavePadre = $"{prefijo}/{nivel - subir}/{ty / factor}/{txReal / factor}";
                    if (!Teselas.TryGetValue(clavePadre, out var padre)) continue;
                    var parte = (double)Tamano / factor;
                    var origen = new Rect((txReal % factor) * parte, (ty % factor) * parte, parte, parte);
                    context.DrawImage(padre, origen, destino);
                    break;
                }
            }
        }
    }

    private void Pedir(string clave, string url)
    {
        if (Pendientes.Contains(clave) || Fallidas.Contains(clave)) return;
        Pendientes.Add(clave);
        _ = Task.Run(async () =>
        {
            Bitmap? bitmap = null;
            try
            {
                var bytes = await Http.GetByteArrayAsync(url);
                bitmap = new Bitmap(new MemoryStream(bytes));
            }
            catch (Exception)
            {
            }
            Dispatcher.UIThread.Post(() =>
            {
                Pendientes.Remove(clave);
                if (bitmap != null) Teselas[clave] = bitmap;
                else Fallidas.Add(clave);
                InvalidateVisual();
            });
        });
    }

    private static Point Medio(Point a, Point b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);

    private int VerticeCercano(Point p, double radio)
    {
        if (Editable == null) return -1;
        for (var i = Editable.Count - 1; i >= 0; i--)
        {
            var v = APantalla(Editable[i]);
            if (Math.Abs(v.X - p.X) <= radio && Math.Abs(v.Y - p.Y) <= radio) return i;
        }
        return -1;
    }

    private int MedioCercano(Point p)
    {
        if (Editable is not { Count: >= 3 } editable) return -1;
        for (var i = 0; i < editable.Count; i++)
        {
            var medio = Medio(APantalla(editable[i]), APantalla(editable[(i + 1) % editable.Count]));
            if (Math.Abs(medio.X - p.X) <= 7 && Math.Abs(medio.Y - p.Y) <= 7) return i;
        }
        return -1;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var punto = e.GetPosition(this);
        var propiedades = e.GetCurrentPoint(this).Properties;

        if (propiedades.IsRightButtonPressed)
        {
            var indice = VerticeCercano(punto, 9);
            if (indice >= 0 && Editable!.Count > 3)
            {
                Editable.RemoveAt(indice);
                EditableCambio?.Invoke(Editable.ToList());
                InvalidateVisual();
            }
            e.Handled = true;
            return;
        }
        if (!propiedades.IsLeftButtonPressed) return;

        verticeArrastrado = VerticeCercano(punto, 9);
        if (verticeArrastrado < 0)
        {
            var medio = MedioCercano(punto);
            if (medio >= 0)
            {
                Editable!.Insert(medio + 1, AGeografico(punto));
                verticeArrastrado = medio + 1;
            }
        }
        inicioPresion = punto;
        ultimaPosicion = punto;
        arrastrando = false;
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (inicioPresion is not { } inicio) return;
        var punto = e.GetPosition(this);
        if (!arrastrando && (Math.Abs(punto.X - inicio.X) > 4 || Math.Abs(punto.Y - inicio.Y) > 4)) arrastrando = true;
        if (!arrastrando) return;

        if (verticeArrastrado >= 0 && Editable != null)
        {
            Editable[verticeArrastrado] = AGeografico(punto);
        }
        else
        {
            var (cx, cy) = Mundo(lat, lng, zoom);
            var nuevo = Geografico(cx - (punto.X - ultimaPosicion.X), cy - (punto.Y - ultimaPosicion.Y), zoom);
            lat = nuevo.Lat;
            lng = nuevo.Lng;
        }
        ultimaPosicion = punto;
        InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (inicioPresion == null) return;
        var punto = e.GetPosition(this);
        var eraVertice = verticeArrastrado >= 0;
        var huboArrastre = arrastrando;
        inicioPresion = null;
        arrastrando = false;
        verticeArrastrado = -1;
        e.Pointer.Capture(null);

        if (eraVertice)
        {
            EditableCambio?.Invoke(Editable!.ToList());
            InvalidateVisual();
            return;
        }
        if (huboArrastre || e.InitialPressMouseButton != MouseButton.Left) return;

        var geografico = AGeografico(punto);
        foreach (var capa in Poligonos.Where(p => p.AlClic != null && p.Vertices.Count >= 3).OrderByDescending(p => p.ZIndex))
        {
            if (!Contiene(capa.Vertices.Select(APantalla).ToList(), punto)) continue;
            capa.AlClic!(geografico);
            return;
        }
        AlClicMapa?.Invoke(geografico);
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        var punto = e.GetPosition(this);
        var antes = AGeografico(punto);
        zoom = Math.Clamp(zoom + (e.Delta.Y > 0 ? 0.5 : -0.5), ZoomMinimo, ZoomMaximo);
        var (ax, ay) = Mundo(antes.Lat, antes.Lng, zoom);
        var centro = Geografico(ax - (punto.X - Bounds.Width / 2), ay - (punto.Y - Bounds.Height / 2), zoom);
        lat = centro.Lat;
        lng = centro.Lng;
        InvalidateVisual();
        e.Handled = true;
    }

    public void Acercar(double paso)
    {
        zoom = Math.Clamp(zoom + paso, ZoomMinimo, ZoomMaximo);
        InvalidateVisual();
    }

    private static bool Contiene(IReadOnlyList<Point> poligono, Point p)
    {
        var dentro = false;
        for (int i = 0, j = poligono.Count - 1; i < poligono.Count; j = i++)
        {
            var a = poligono[i];
            var b = poligono[j];
            if ((a.Y > p.Y) != (b.Y > p.Y) && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) dentro = !dentro;
        }
        return dentro;
    }

    public static Control ConControles(MapaSatelital mapa)
    {
        var grid = new Grid();
        grid.Children.Add(mapa);
        var botones = new StackPanel
        {
            Spacing = 4,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(8),
        };
        foreach (var (icono, paso) in new[] { (Ico.Mas, 1.0), ("Minus", -1.0) })
        {
            var boton = new Button
            {
                Content = UiDron.I(icono, UiDron.Texto, 16),
                Width = 32,
                Height = 32,
                Padding = new Thickness(0),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
            };
            boton.Classes.Add("btn");
            boton.Classes.Add("outline");
            boton.Click += (_, _) => mapa.Acercar(paso);
            botones.Children.Add(boton);
        }
        grid.Children.Add(botones);
        return grid;
    }
}
