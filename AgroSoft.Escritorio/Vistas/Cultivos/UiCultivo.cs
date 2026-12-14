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
    public const string Escala = "Scale";
    public const string Recorte = "Crop";
    public const string Tareas = "ClipboardList";
    public const string Editar = "Pen";
}

public static class UiCultivo
{
    /// <summary>
    /// Icono y color según el cultivo, los mismos de la web: café grano café, mora uva morada,
    /// lulo cítrico naranja, plátano amarillo pollo, aguacate verde. Si no se reconoce, la hoja verde.
    /// </summary>
    public static (string Icono, string Fondo, string Tinta) IconoDeCultivo(string? nombre)
    {
        var n = Novedades.UiNovedad.Normalizar(nombre);
        (string, string, string) r =
            n.Contains("cafe") ? ("Bean", "#FEF3C7", "#92400E")
            : n.Contains("mora") || n.Contains("uva") || n.Contains("fresa") ? ("Grape", "#F3E8FF", "#7E22CE")
            : n.Contains("lulo") || n.Contains("naranja") || n.Contains("limon") || n.Contains("mandarina") ? ("Citrus", "#FFF3E0", "#F16C07")
            : n.Contains("platano") || n.Contains("banano") || n.Contains("guineo") ? ("Banana", "#FFFAD1", "#E6B800")
            : n.Contains("aguacate") ? ("Leaf", "#DCFCE7", "#15803D")
            : ("Leaf", "#EBF3ED", "#2D7A3E");
        // Si esta versión de los iconos no trae alguno, se usa la hoja
        if (!Enum.TryParse<Lucide.Avalonia.LucideIconKind>(r.Item1, out _)) r.Item1 = "Leaf";
        return r;
    }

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
            ? f.ToString("dd 'de' MMM 'de' yyyy", Colombia).Replace(".", string.Empty)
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
            "A" => ("Primera", "#DCFCE7", "#15803D"),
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

    /// <summary>Destino de la cosecha como etiqueta, con los colores de la web.</summary>
    public static Control Destino(string? destino)
    {
        if (string.IsNullOrWhiteSpace(destino)) return Celda("—");
        var (fondo, tinta) = destino switch
        {
            "Venta" => ("#D1FAE5", "#047857"),
            "Almacenamiento" => ("#E0F2FE", "#0369A1"),
            "Autoconsumo" => ("#FEF3C7", "#92400E"),
            "Transformación" => ("#EDE9FE", "#6D28D9"),
            _ => (UiDron.MutedFondo, UiDron.Muted),
        };
        return new Border
        {
            Background = UiDron.C(fondo),
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(8, 2),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Child = UiDron.T(destino, 10, tinta, FontWeight.Bold, false),
        };
    }

    /// <summary>Nombre del cultivo con su icono redondo de color, como en las tablas de la web.</summary>
    public static Control NombreConIcono(string? nombre)
    {
        var (icono, fondo, tinta) = IconoDeCultivo(nombre);
        return UiDron.Fila(8,
            new Border
            {
                Width = 24,
                Height = 24,
                CornerRadius = new CornerRadius(999),
                Background = UiDron.C(fondo),
                Child = UiDron.I(icono, tinta, 12),
            },
            Celda(string.IsNullOrWhiteSpace(nombre) ? "—" : nombre, UiDron.Texto, FontWeight.Bold));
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
                Background = esActiva ? UiDron.C("#FFFFFF") : Brushes.Transparent,
                BorderBrush = esActiva ? UiDron.C("#1A2D7A3E") : null,
                BorderThickness = new Thickness(esActiva ? 1 : 0),
                BoxShadow = esActiva ? BoxShadows.Parse("0 1 2 0 #0D000000") : default,
                Child = texto,
            };
            if (!esActiva)
            {
                boton.PointerEntered += (_, _) => texto.Foreground = UiDron.Tc("#CC2D7A3E");
                boton.PointerExited += (_, _) => texto.Foreground = UiDron.Tc("#992D7A3E");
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
                boton.PointerEntered += (_, _) => texto.Foreground = UiDron.Tc(UiDron.Texto);
                boton.PointerExited += (_, _) => texto.Foreground = UiDron.Tc(UiDron.Muted);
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
            Background = UiDron.C("#FFFFFF"),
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
