using System;
using System.Collections.Generic;
using System.Globalization;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Cultivos;

public static class IcoCultivo
{
    public const string Escala = "M16 16 L19 8 L22 16 M2 16 L5 8 L8 16 M7 21 H17 M12 3 V21 M3 7 H5 C7 7 10 6 12 5 C14 6 17 7 19 7 H21 M16 16 C16.87 16.65 17.92 17 19 17 C20.08 17 21.13 16.65 22 16 M2 16 C2.87 16.65 3.92 17 5 17 C6.08 17 7.13 16.65 8 16";
    public const string Recorte = "M6 2 V14 A2 2 0 0 0 8 16 H20 M2 6 H14 A2 2 0 0 1 16 8 V20";
    public const string Tareas = "M9 2 H15 A1 1 0 0 1 16 3 V5 A1 1 0 0 1 15 6 H9 A1 1 0 0 1 8 5 V3 A1 1 0 0 1 9 2 Z M16 4 H18 A2 2 0 0 1 20 6 V20 A2 2 0 0 1 18 22 H6 A2 2 0 0 1 4 20 V6 A2 2 0 0 1 6 4 H8 M12 11 H16 M12 16 H16 M8 11 H8.01 M8 16 H8.01";
    public const string Editar = "M17 3 A2.85 2.83 0 1 1 21 7 L7.5 20.5 L2 22 L3.5 16.5 Z";
}

public static class UiCultivo
{
    public const string IconoFondo = "#EBF3ED";

    public static readonly string[] Tipos = { "Tomate", "Maíz", "Lechuga", "Papa", "Cebolla", "Pimiento", "Pepino", "Café", "Otro" };

    private static readonly CultureInfo Colombia = new("es-CO");

    public static string Numero(double valor, int decimales = 0) =>
        valor.ToString(decimales == 0 ? "#,##0" : "#,##0." + new string('#', decimales), Colombia);

    public static string Pesos(double valor) => "$ " + valor.ToString("#,##0", Colombia);

    public static string Fecha(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return "—";
        var texto = valor.Length >= 10 ? valor[..10] : valor;
        return DateTime.TryParseExact(texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var f)
            ? f.ToString("dd MMM yyyy", Colombia)
            : valor;
    }

    public static DateTime? FechaLocal(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor) || valor.Length < 10) return null;
        return DateTime.TryParseExact(valor[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var f) ? f : null;
    }

    public static string Unidad(string? unidad) => unidad switch
    {
        null or "" or "kg" => "kg",
        "toneladas" => "Toneladas",
        "unidades" => "Unidades",
        "bultos" => "Bultos",
        "cajas" => "Cajas",
        _ => unidad,
    };

    public static string EtiquetaEstado(string estado) => estado switch
    {
        "activo" => "Activo",
        "finalizado" => "Finalizado",
        "cancelado" => "Cancelado",
        _ => estado,
    };

    public static Border Estado(string estado) => estado switch
    {
        "cancelado" => UiDron.Badge("Cancelado", "#FEE2E2", "#B91C1C"),
        "Pendiente" => UiDron.Badge("Pendiente", "#FEE2E2", "#B91C1C"),
        "En_progreso" => UiDron.Badge("En progreso", "#FFF3E0", "#F16C07"),
        "Completada" => UiDron.Badge("Completada", "#569058", "#FFFFFF"),
        _ => UiDron.Badge(EtiquetaEstado(estado), "#569058", "#FFFFFF"),
    };

    public static Border Calidad(string calidad)
    {
        var (texto, fondo, color) = calidad switch
        {
            "A" => ("Primera", "#569058", "#FFFFFF"),
            "B" => ("Segunda", "#FFF3E0", "#F16C07"),
            "C" => ("Tercera", "#FEE2E2", "#B91C1C"),
            _ => (calidad, UiDron.MutedFondo, UiDron.Muted),
        };
        return new Border
        {
            Background = UiDron.C(fondo),
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(8, 2),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Child = UiDron.T(texto, 10, color, FontWeight.Bold, false),
        };
    }

    public static (string Fondo, string Icono) ColorTipo(string tipo) => tipo switch
    {
        "Tomate" => ("#FEE2E2", "#EF4444"),
        "Maíz" => ("#DBEAFE", "#2563EB"),
        "Cebolla" => ("#F3E8FF", "#A855F7"),
        _ => (IconoFondo, UiDron.Primario),
    };

    public static T Clic<T>(T control, Action accion) where T : Control
    {
        control.Cursor = new Cursor(StandardCursorType.Hand);
        control.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
        {
            if (e.InitialPressMouseButton == MouseButton.Left)
            {
                e.Handled = true;
                accion();
            }
        }, RoutingStrategies.Bubble);
        return control;
    }

    public static Control Segmentos(string[] titulos, string activa, Action<string> cambiar)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(string.Join(",", Array.ConvertAll(titulos, _ => "*"))) };
        for (var i = 0; i < titulos.Length; i++)
        {
            var titulo = titulos[i];
            var esActiva = titulo == activa;
            var texto = UiDron.T(titulo, 14, esActiva ? UiDron.Primario : "#992D7A3E", FontWeight.SemiBold, false);
            texto.HorizontalAlignment = HorizontalAlignment.Center;
            var boton = new Border
            {
                Padding = new Thickness(0, 10),
                CornerRadius = new CornerRadius(8),
                Background = esActiva ? Brushes.White : Brushes.Transparent,
                BorderBrush = esActiva ? UiDron.C("#1A2D7A3E") : null,
                BorderThickness = new Thickness(esActiva ? 1 : 0),
                BoxShadow = esActiva ? BoxShadows.Parse("0 1 2 0 #0D000000") : default,
                Child = texto,
            };
            if (!esActiva)
            {
                boton.PointerEntered += (_, _) => texto.Foreground = UiDron.C("#CC2D7A3E");
                boton.PointerExited += (_, _) => texto.Foreground = UiDron.C("#992D7A3E");
            }
            Grid.SetColumn(boton, i);
            grid.Children.Add(Clic(boton, () => cambiar(titulo)));
        }
        return new Border
        {
            Background = UiDron.C("#1A2D7A3E"),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(4),
            Child = grid,
        };
    }

    public static Control Subpestanas(string[] titulos, string activa, Action<string> cambiar)
    {
        var fila = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var titulo in titulos)
        {
            var clave = titulo.Split(" (")[0];
            var esActiva = clave == activa;
            var texto = UiDron.T(titulo, 14, esActiva ? UiDron.Primario : UiDron.Muted, FontWeight.SemiBold, false);
            var boton = new Border
            {
                Padding = new Thickness(16, 12),
                BorderBrush = UiDron.C(esActiva ? UiDron.Primario : "#00000000"),
                BorderThickness = new Thickness(0, 0, 0, 2),
                Background = Brushes.Transparent,
                Child = texto,
            };
            if (!esActiva)
            {
                boton.PointerEntered += (_, _) => texto.Foreground = UiDron.C(UiDron.Texto);
                boton.PointerExited += (_, _) => texto.Foreground = UiDron.C(UiDron.Muted);
            }
            fila.Children.Add(Clic(boton, () => cambiar(clave)));
        }
        return fila;
    }

    public static Control Vacio(string icono, string titulo, string descripcion, Control? accion = null, bool punteado = false)
    {
        var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, punteado ? 48 : 64) };
        var ico = UiDron.I(icono, "#665A6C5A", 36);
        ico.HorizontalAlignment = HorizontalAlignment.Center;
        ico.Margin = new Thickness(0, 0, 0, 12);
        panel.Children.Add(ico);
        var t = UiDron.T(titulo, 14, UiDron.Texto, FontWeight.SemiBold);
        t.HorizontalAlignment = HorizontalAlignment.Center;
        t.Margin = new Thickness(0, 0, 0, 4);
        panel.Children.Add(t);
        var d = UiDron.T(descripcion, 12, UiDron.Muted);
        d.HorizontalAlignment = HorizontalAlignment.Center;
        d.TextAlignment = TextAlignment.Center;
        panel.Children.Add(d);
        if (accion != null)
        {
            accion.HorizontalAlignment = HorizontalAlignment.Center;
            accion.Margin = new Thickness(0, 12, 0, 0);
            panel.Children.Add(accion);
        }
        if (!punteado) return panel;
        return new Border
        {
            Background = UiDron.C("#4DE8F0E6"),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Child = panel,
        };
    }

    public static Border Tabla(string[] columnas, string anchos, List<Control[]> filas, Control[]? pie = null, double relleno = 16)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(anchos) };
        var fila = 0;
        void Agregar(Control[] celdas, string fondo, bool esPie, bool ultima)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var fondoFila = new Border
            {
                Background = UiDron.C(fondo),
                BorderBrush = UiDron.C(esPie ? "#332D7A3E" : UiDron.Borde),
                BorderThickness = esPie ? new Thickness(0, 2, 0, 0) : new Thickness(0, 0, 0, ultima ? 0 : 1),
            };
            Grid.SetRow(fondoFila, fila);
            Grid.SetColumnSpan(fondoFila, columnas.Length);
            grid.Children.Add(fondoFila);
            for (var c = 0; c < celdas.Length && c < columnas.Length; c++)
            {
                var envoltura = new Border { Padding = new Thickness(relleno, relleno == 16 ? 12 : 10), Child = celdas[c], VerticalAlignment = VerticalAlignment.Center };
                Grid.SetRow(envoltura, fila);
                Grid.SetColumn(envoltura, c);
                grid.Children.Add(envoltura);
            }
            fila++;
        }

        var cabecera = new Control[columnas.Length];
        for (var i = 0; i < columnas.Length; i++) cabecera[i] = UiDron.T(columnas[i], 12, UiDron.Muted, FontWeight.SemiBold, false);
        Agregar(cabecera, UiDron.MutedFondo, false, false);
        for (var i = 0; i < filas.Count; i++)
        {
            Agregar(filas[i], i % 2 == 0 ? "#FFFFFF" : relleno == 16 ? "#1AE8F0E6" : "#33E8F0E6", false, pie == null && i == filas.Count - 1);
        }
        if (pie != null) Agregar(pie, "#0D2D7A3E", true, true);

        return new Border
        {
            Background = Brushes.White,
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            ClipToBounds = true,
            BoxShadow = BoxShadows.Parse("0 1 2 0 #0D000000"),
            Child = new ScrollViewer
            {
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
                Content = grid,
            },
        };
    }

    public static TextBlock Celda(string texto, string color = UiDron.Muted, FontWeight? peso = null, double max = 0)
    {
        var t = UiDron.T(texto, 12, color, peso, false);
        if (max > 0) t.MaxWidth = max;
        return t;
    }
}
