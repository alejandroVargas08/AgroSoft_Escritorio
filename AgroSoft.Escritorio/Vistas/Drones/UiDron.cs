using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Path = Avalonia.Controls.Shapes.Path;

namespace AgroSoft.Escritorio.Vistas.Drones;

public static class Ico
{
    public const string Avion = "M17.8 19.2 L16 11 L19.5 7.5 C21 6 21.5 4 21 3 C20 2.5 18 3 16.5 4.5 L13 8 L4.8 6.2 C4.3 6.1 3.9 6.3 3.7 6.7 L3.4 7.2 C3.2 7.7 3.3 8.2 3.7 8.5 L9 12 L7 15 H4 L3 16 L6 18 L8 21 L9 20 V17 L12 15 L15.5 20.3 C15.8 20.7 16.3 20.8 16.8 20.6 L17.3 20.4 C17.7 20.1 17.9 19.7 17.8 19.2 Z";
    public const string Mas = "M5 12 H19 M12 5 V19";
    public const string Camara = "M14.5 4 H9.5 L7 7 H4 A2 2 0 0 0 2 9 V18 A2 2 0 0 0 4 20 H20 A2 2 0 0 0 22 18 V9 A2 2 0 0 0 20 7 H17 Z M9 13 A3 3 0 1 0 15 13 A3 3 0 1 0 9 13 Z";
    public const string Satelite = "M13 7 L9 3 L5 7 L9 11 M17 11 L21 15 L17 19 L13 15 M8 12 L12 16 L16 12 L12 8 Z M16 8 L19 5 M9 21 A6 6 0 0 0 3 15 M13 21 A10 10 0 0 0 3 11";
    public const string Lapiz = "M21.174 6.812 A1 1 0 0 0 17.188 2.826 L3.842 16.174 A2 2 0 0 0 3.336 17.008 L2.015 21.358 A0.5 0.5 0 0 0 2.638 21.98 L6.989 20.66 A2 2 0 0 0 7.823 20.158 Z";
    public const string Encender = "M12 2 V12 M18.4 6.6 A9 9 0 1 1 5.6 6.6";
    public const string Basura = "M3 6 H21 M19 6 V20 A2 2 0 0 1 17 22 H7 A2 2 0 0 1 5 20 V6 M8 6 V4 A2 2 0 0 1 10 2 H14 A2 2 0 0 1 16 4 V6 M10 11 V17 M14 11 V17";
    public const string Calendario = "M8 2 V6 M16 2 V6 M5 4 H19 A2 2 0 0 1 21 6 V20 A2 2 0 0 1 19 22 H5 A2 2 0 0 1 3 20 V6 A2 2 0 0 1 5 4 Z M3 10 H21";
    public const string Pin = "M20 10 C20 14.993 14.461 20.193 12.601 21.799 A1 1 0 0 1 11.399 21.799 C9.539 20.193 4 14.993 4 10 A8 8 0 0 1 20 10 Z M9 10 A3 3 0 1 0 15 10 A3 3 0 1 0 9 10 Z";
    public const string Montana = "M8 3 L12 11 L17 6 L22 21 H2 Z";
    public const string Imagenes = "M18 22 H4 A2 2 0 0 1 2 20 V6 M22 13 L19.28 10.28 A2 2 0 0 0 16.46 10.28 L10 16.74 M8 2 H20 A2 2 0 0 1 22 4 V16 A2 2 0 0 1 20 18 H8 A2 2 0 0 1 6 16 V4 A2 2 0 0 1 8 2 Z M11 7 A1 1 0 1 0 13 7 A1 1 0 1 0 11 7 Z";
    public const string Subir = "M12 3 V15 M17 8 L12 3 L7 8 M21 15 V19 A2 2 0 0 1 19 21 H5 A2 2 0 0 1 3 19 V15";
    public const string Nube = "M12 13 V21 M4 14.899 A7 7 0 1 1 15.71 8 H17.5 A4.5 4.5 0 0 1 20 16.242 M8 17 L12 13 L16 17";
    public const string Alerta = "M21.73 18 L13.73 4 A2 2 0 0 0 10.25 4 L2.25 18 A2 2 0 0 0 4 21 H20 A2 2 0 0 0 21.73 18 M12 9 V13 M12 17 H12.01";
    public const string Check = "M20 6 L9 17 L4 12";
    public const string CheckCirculo = "M2 12 A10 10 0 1 0 22 12 A10 10 0 1 0 2 12 Z M9 12 L11 14 L15 10";
    public const string XCirculo = "M2 12 A10 10 0 1 0 22 12 A10 10 0 1 0 2 12 Z M15 9 L9 15 M9 9 L15 15";
    public const string X = "M18 6 L6 18 M6 6 L18 18";
    public const string Play = "M6 3 L20 12 L6 21 Z";
    public const string Barras = "M3 3 V19 A2 2 0 0 0 5 21 H21 M18 17 V9 M13 17 V5 M8 17 V14";
    public const string Info = "M2 12 A10 10 0 1 0 22 12 A10 10 0 1 0 2 12 Z M12 16 V12 M12 8 H12.01";
    public const string Bot = "M12 8 V4 H8 M6 8 H18 A2 2 0 0 1 20 10 V18 A2 2 0 0 1 18 20 H6 A2 2 0 0 1 4 18 V10 A2 2 0 0 1 6 8 Z M2 14 H4 M20 14 H22 M15 13 V15 M9 13 V15";
    public const string Brote = "M7 20 H17 M10 20 C15.5 17.5 10.8 13.6 13 10 M9.5 9.4 C10.6 10.2 11.3 11.6 11.8 13.1 C9.8 13.5 8.3 13.5 7 12.8 C5.8 12.2 4.7 10.9 4 8.6 C6.8 8.1 8.4 8.6 9.5 9.4 Z M14.1 6 A7 7 0 0 0 13 10 C14.9 9.9 16.3 9.4 17.3 8.6 C18.3 7.6 18.9 6.3 19 4 C16.3 4.1 15 5 14.1 6 Z";
    public const string Hoja = "M11 20 A7 7 0 0 1 9.8 6.1 C15.5 5 17 4.48 19 2 C20 4 21 6.18 21 10 C21 15.5 16.22 20 11 20 Z M2 21 C2 18 3.85 15.64 7.08 15 C9.5 14.52 12 13 13 12";
    public const string Gotas = "M7 16.3 C9.2 16.3 11 14.47 11 12.24 C11 11.07 10.43 9.96 9.29 9.02 C8.15 8.08 7.29 6.68 7 5.2 C6.71 6.68 5.86 8.09 4.71 9.02 C3.56 9.95 3 11.08 3 12.24 C3 14.47 4.8 16.3 7 16.3 Z M12.56 6.6 A10.97 10.97 0 0 0 14 3.02 C14.5 5.5 16 7.9 18 9.5 C20 11.1 21 13 21 15 A6.98 6.98 0 0 1 9.8 20.6";
    public const string Bombillo = "M15 14 C15.2 13 15.7 12.3 16.5 11.5 C17.5 10.6 18 9.3 18 8 A6 6 0 0 0 6 8 C6 9 6.2 10.2 7.5 11.5 C8.2 12.2 8.8 13 9 14 M9 18 H15 M10 22 H14";
    public const string Archivo = "M15 2 H6 A2 2 0 0 0 4 4 V20 A2 2 0 0 0 6 22 H18 A2 2 0 0 0 20 20 V7 Z M14 2 V6 A2 2 0 0 0 16 8 H20 M10 12 A2 2 0 1 0 10 16 A2 2 0 1 0 10 12 Z M20 17 L18.4 15.4 A2 2 0 0 0 15.6 15.4 L9 22";
    public const string Cargando = "M21 12 A9 9 0 1 1 12 3";
    public const string Buscar = "M3 11 A8 8 0 1 0 19 11 A8 8 0 1 0 3 11 Z M21 21 L16.65 16.65";
    public const string Atras = "M12 19 L5 12 L12 5 M19 12 H5";
    public const string Abajo = "M6 9 L12 15 L18 9";
    public const string Arriba = "M18 15 L12 9 L6 15";
}

public static class UiDron
{
    public const string Texto = "#1A2E1A";
    public const string Muted = "#5A6C5A";
    public const string Primario = "#2D7A3E";
    public const string MutedFondo = "#E8F0E6";
    public const string Borde = "#262D7A3E";

    public static readonly (string Clave, string Texto, string Color)[] Clases =
    {
        ("SALUDABLE", "Saludable", "#10B981"),
        ("ESTRES_MODERADO", "Estrés moderado", "#F59E0B"),
        ("ESTRES_ALTO", "Estrés alto", "#DC2626"),
        ("SIN_VEGETACION", "Sin vegetación", "#9CA3AF"),
    };

    private static readonly Dictionary<string, Bitmap> Cache = new();

    public static IBrush C(string hex) => FormatoDron.Color(hex);

    public static TextBlock T(string texto, double tamano = 14, string color = Texto, FontWeight? peso = null, bool envolver = true)
    {
        return new TextBlock
        {
            Text = texto,
            FontSize = tamano,
            Foreground = C(color),
            FontWeight = peso ?? FontWeight.Normal,
            TextWrapping = envolver ? TextWrapping.Wrap : TextWrapping.NoWrap,
            TextTrimming = envolver ? TextTrimming.None : TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    public static Viewbox I(string datos, string color, double tamano = 16)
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

    public static StackPanel Fila(double espacio, params Control[] hijos)
    {
        var fila = new StackPanel { Orientation = Orientation.Horizontal, Spacing = espacio };
        foreach (var h in hijos) fila.Children.Add(h);
        return fila;
    }

    public static Control IconoTexto(string icono, string texto, string color = Muted, double tamano = 12)
    {
        return Fila(4, I(icono, color, tamano + 1), T(texto, tamano, color, envolver: false));
    }

    public static Border Badge(string texto, string fondo, string color, string? icono = null)
    {
        Control contenido = icono == null ? T(texto, 12, color, FontWeight.SemiBold, false) : Fila(4, I(icono, color, 12), T(texto, 12, color, FontWeight.SemiBold, false));
        return new Border
        {
            Background = C(fondo),
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(8, 2),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = contenido,
        };
    }

    public static Border BadgeEstadoVuelo(string estado)
    {
        var (texto, fondo, color) = FormatoDron.Estado(estado);
        return Badge(texto, fondo, color, estado == "ANALIZANDO" ? Ico.Cargando : null);
    }

    public static Button Btn(string texto, string variante = "primary", string? icono = null, bool chico = false, Action? clic = null)
    {
        var colorIcono = variante is "primary" or "danger" ? "#FFFFFF" : variante == "rojo" ? "#DC2626" : Texto;
        var contenido = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        if (icono != null) contenido.Children.Add(I(icono, colorIcono, chico ? 14 : 16));
        if (texto.Length > 0) contenido.Children.Add(new TextBlock { Text = texto, VerticalAlignment = VerticalAlignment.Center });

        var boton = new Button { Content = contenido };
        boton.Classes.Add("btn");
        if (variante == "rojo")
        {
            boton.Classes.Add("ghost");
            boton.Classes.Add("rojo");
        }
        else
        {
            boton.Classes.Add(variante);
        }
        if (chico) boton.Classes.Add("sm");
        if (clic != null) boton.Click += (_, _) => clic();
        return boton;
    }

    public static Border Card(Control hijo, Thickness? relleno = null, Action? clic = null)
    {
        var borde = new Border { Child = hijo };
        borde.Classes.Add("card");
        if (relleno is { } r) borde.Padding = r;
        if (clic != null)
        {
            borde.Classes.Add("clic");
            borde.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
            {
                if (e.InitialPressMouseButton == MouseButton.Left) clic();
            }, RoutingStrategies.Bubble);
        }
        return borde;
    }

    public static Control Barra(Dictionary<string, double> distribucion, bool alta = false)
    {
        var grid = new Grid { Height = alta ? 12 : 6, ClipToBounds = true };
        var fondo = new Border { Background = C(MutedFondo), CornerRadius = new CornerRadius(999) };
        var total = 0.0;
        var columnas = new List<string>();
        foreach (var (clave, _, _) in Clases)
        {
            var v = distribucion.TryGetValue(clave, out var x) ? Math.Max(x, 0) : 0;
            total += v;
            columnas.Add($"{Math.Max(v, 0.0001).ToString(CultureInfo.InvariantCulture)}*");
        }
        columnas.Add($"{Math.Max(100 - total, 0.0001).ToString(CultureInfo.InvariantCulture)}*");
        grid.ColumnDefinitions = new ColumnDefinitions(string.Join(",", columnas));
        Grid.SetColumnSpan(fondo, columnas.Count);
        grid.Children.Add(fondo);
        for (var i = 0; i < Clases.Length; i++)
        {
            var v = distribucion.TryGetValue(Clases[i].Clave, out var x) ? x : 0;
            if (v <= 0) continue;
            var segmento = new Border { Background = C(Clases[i].Color) };
            ToolTip.SetTip(segmento, $"{Clases[i].Texto}: {v:0.0} %");
            Grid.SetColumn(segmento, i);
            grid.Children.Add(segmento);
        }
        return new Border { CornerRadius = new CornerRadius(999), ClipToBounds = true, Child = grid };
    }

    public static Control BarraSimple(double porcentaje, string color, double alto = 6)
    {
        var p = Math.Clamp(porcentaje, 0, 100);
        var grid = new Grid
        {
            Height = alto,
            ColumnDefinitions = new ColumnDefinitions($"{Math.Max(p, 0.0001).ToString(CultureInfo.InvariantCulture)}*,{Math.Max(100 - p, 0.0001).ToString(CultureInfo.InvariantCulture)}*"),
        };
        var fondo = new Border { Background = C(MutedFondo), CornerRadius = new CornerRadius(999) };
        Grid.SetColumnSpan(fondo, 2);
        grid.Children.Add(fondo);
        if (p > 0) grid.Children.Add(new Border { Background = C(color), CornerRadius = new CornerRadius(999) });
        return grid;
    }

    public static Control Cabecera(string titulo, string subtitulo, Action? atras, params Control[] acciones)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
        if (atras != null)
        {
            var boton = Btn(string.Empty, "ghost", "M15 18 L9 12 L15 6", clic: atras);
            ((Viewbox)((StackPanel)boton.Content!).Children[0]).Width = 20;
            ((Viewbox)((StackPanel)boton.Content!).Children[0]).Height = 20;
            boton.Padding = new Thickness(8);
            boton.Margin = new Thickness(0, 0, 12, 0);
            boton.VerticalAlignment = VerticalAlignment.Top;
            grid.Children.Add(boton);
        }
        var textos = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Top };
        textos.Children.Add(T(titulo, 20, Texto, FontWeight.Bold));
        if (subtitulo.Length > 0) textos.Children.Add(T(subtitulo, 14, Muted));
        Grid.SetColumn(textos, 1);
        grid.Children.Add(textos);
        if (acciones.Length > 0)
        {
            var panel = new WrapPanel { ItemSpacing = 8, LineSpacing = 8, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(12, 0, 0, 0) };
            foreach (var a in acciones) panel.Children.Add(a);
            Grid.SetColumn(panel, 2);
            grid.Children.Add(panel);
        }
        return grid;
    }

    public static Control Pestanas(string[] titulos, string activa, Action<string> cambiar)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(string.Join(",", titulos.Select(_ => "*"))) };
        for (var i = 0; i < titulos.Length; i++)
        {
            var titulo = titulos[i];
            var boton = new Button { Content = titulo, Margin = new Thickness(i == 0 ? 0 : 2, 0, 0, 0) };
            boton.Classes.Add("segmento");
            boton.Classes.Add("grande");
            boton.Classes.Set("activo", titulo == activa);
            boton.Click += (_, _) => cambiar(titulo);
            Grid.SetColumn(boton, i);
            grid.Children.Add(boton);
        }
        return new Border { Background = C(MutedFondo), CornerRadius = new CornerRadius(8), Padding = new Thickness(4), Child = grid };
    }

    public static Control StatCard(string icono, string etiqueta, Control valor, string? sub = null, string color = "primary")
    {
        var (fondo, tinta) = color switch
        {
            "amber" => ("#FEF3C7", "#B45309"),
            "emerald" => ("#D1FAE5", "#047857"),
            "red" => ("#FEE2E2", "#B91C1C"),
            "blue" => ("#DBEAFE", "#1D4ED8"),
            _ => ("#1A2D7A3E", Primario),
        };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        grid.Children.Add(new Border
        {
            Background = C(fondo),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 12, 0),
            Child = I(icono, tinta, 20),
        });
        var textos = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        textos.Children.Add(T(etiqueta, 12, Muted));
        textos.Children.Add(valor);
        if (sub != null) textos.Children.Add(T(sub, 12, Muted));
        Grid.SetColumn(textos, 1);
        grid.Children.Add(textos);
        return Card(grid);
    }

    public static Control Vacio(string icono, string titulo, string descripcion, Control? accion = null)
    {
        var panel = new StackPanel { Spacing = 4, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 48) };
        var caja = I(icono, Muted, 32);
        caja.HorizontalAlignment = HorizontalAlignment.Center;
        panel.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(16),
            Background = C(MutedFondo),
            Padding = new Thickness(16),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 12),
            Child = caja,
        });
        var t = T(titulo, 15, Texto, FontWeight.SemiBold);
        t.HorizontalAlignment = HorizontalAlignment.Center;
        panel.Children.Add(t);
        var d = T(descripcion, 14, Muted);
        d.TextAlignment = TextAlignment.Center;
        d.MaxWidth = 320;
        d.HorizontalAlignment = HorizontalAlignment.Center;
        panel.Children.Add(d);
        if (accion != null)
        {
            accion.HorizontalAlignment = HorizontalAlignment.Center;
            accion.Margin = new Thickness(0, 12, 0, 0);
            panel.Children.Add(accion);
        }
        return panel;
    }

    public static Border Aviso(string texto, string tipo = "error", Control? accion = null, string? icono = null)
    {
        var (fondo, borde, color) = tipo switch
        {
            "info" => ("#EFF6FF", "#BFDBFE", "#1E40AF"),
            "aviso" => ("#FFFBEB", "#FDE68A", "#92400E"),
            "exito" => ("#ECFDF5", "#A7F3D0", "#065F46"),
            _ => ("#FEF2F2", "#FECACA", "#B91C1C"),
        };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        if (icono != null)
        {
            var ico = I(icono, color, 16);
            ico.VerticalAlignment = VerticalAlignment.Top;
            ico.Margin = new Thickness(0, 1, 8, 0);
            grid.Children.Add(ico);
        }
        var t = T(texto, 13, color);
        Grid.SetColumn(t, 1);
        grid.Children.Add(t);
        if (accion != null)
        {
            accion.Margin = new Thickness(12, 0, 0, 0);
            Grid.SetColumn(accion, 2);
            grid.Children.Add(accion);
        }
        return new Border
        {
            Background = C(fondo),
            BorderBrush = C(borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12),
            Child = grid,
        };
    }

    public static Border Esqueleto(double alto, double? ancho = null) => new()
    {
        Height = alto,
        Width = ancho ?? double.NaN,
        CornerRadius = new CornerRadius(12),
        Background = C(MutedFondo),
        HorizontalAlignment = ancho == null ? HorizontalAlignment.Stretch : HorizontalAlignment.Left,
    };

    public static Grid Rejilla(int columnas, double espacio, IEnumerable<Control> hijos)
    {
        var partes = new List<string>();
        for (var i = 0; i < columnas; i++)
        {
            if (i > 0) partes.Add(espacio.ToString(CultureInfo.InvariantCulture));
            partes.Add("*");
        }
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(string.Join(",", partes)) };
        var lista = hijos.ToList();
        var filas = (lista.Count + columnas - 1) / columnas;
        for (var f = 0; f < filas; f++)
        {
            if (f > 0) grid.RowDefinitions.Add(new RowDefinition(espacio, GridUnitType.Pixel));
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        }
        for (var i = 0; i < lista.Count; i++)
        {
            Grid.SetColumn(lista[i], (i % columnas) * 2);
            Grid.SetRow(lista[i], (i / columnas) * 2);
            grid.Children.Add(lista[i]);
        }
        return grid;
    }

    public static Border Dato(string etiqueta, string valor)
    {
        var panel = new StackPanel();
        panel.Children.Add(T(etiqueta, 12, Muted));
        panel.Children.Add(T(valor, 14, Texto, FontWeight.SemiBold));
        return new Border { Background = C(MutedFondo), CornerRadius = new CornerRadius(8), Padding = new Thickness(8), Child = panel };
    }

    public static Control Imagen(string clave, Func<Task<byte[]?>> cargar, double alto, Stretch ajuste = Stretch.UniformToFill, string fondo = MutedFondo)
    {
        var contenedor = new Grid { Height = alto, Background = C(fondo), ClipToBounds = true };
        var estado = T("Cargando…", 12, fondo == MutedFondo ? Muted : "#B3FFFFFF");
        estado.HorizontalAlignment = HorizontalAlignment.Center;
        contenedor.Children.Add(estado);
        var imagen = new Image { Stretch = ajuste };
        contenedor.Children.Add(imagen);

        if (Cache.TryGetValue(clave, out var guardada))
        {
            imagen.Source = guardada;
            estado.IsVisible = false;
            return contenedor;
        }
        _ = Task.Run(async () =>
        {
            var bytes = await cargar();
            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (bytes == null)
                {
                    estado.Text = "Sin imagen";
                    return;
                }
                try
                {
                    var bitmap = new Bitmap(new MemoryStream(bytes));
                    Cache[clave] = bitmap;
                    imagen.Source = bitmap;
                    estado.IsVisible = false;
                }
                catch (Exception)
                {
                    estado.Text = "Sin imagen";
                }
            });
        });
        return contenedor;
    }

    public static string FechaHora(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return "—";
        return DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var fecha)
            ? fecha.ToLocalTime().ToString("dd MMM, hh:mm tt", new CultureInfo("es-CO"))
            : valor;
    }

    public static string Num(double valor, string formato = "0.00") => valor.ToString(formato, CultureInfo.InvariantCulture);
}
