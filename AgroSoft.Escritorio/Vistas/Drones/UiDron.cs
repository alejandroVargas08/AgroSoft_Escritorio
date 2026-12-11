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
using AgroSoft.Escritorio.Plataforma;
using Lucide.Avalonia;
using Path = Avalonia.Controls.Shapes.Path;

namespace AgroSoft.Escritorio.Vistas.Drones;

public static class Ico
{
    public const string Avion = "Plane";
    public const string Mas = "Plus";
    public const string Camara = "Camera";
    public const string Satelite = "Satellite";
    public const string Lapiz = "Pencil";
    public const string Encender = "Power";
    public const string Basura = "Trash";
    public const string Calendario = "Calendar";
    public const string Pin = "MapPin";
    public const string Montana = "Mountain";
    public const string Imagenes = "Images";
    public const string Subir = "Upload";
    public const string Nube = "CloudUpload";
    public const string Alerta = "TriangleExclamationPoint";
    public const string Check = "Check";
    public const string CheckCirculo = "CircleCheck";
    public const string XCirculo = "CircleX";
    public const string X = "X";
    public const string Play = "Play";
    public const string Barras = "ChartColumn";
    public const string Info = "Info";
    public const string Bot = "Bot";
    public const string Brote = "Sprout";
    public const string Hoja = "Leaf";
    public const string Gotas = "Droplets";
    public const string Bombillo = "Lightbulb";
    public const string Archivo = "FileKey";
    public const string Cargando = "LoaderCircle";
    public const string Buscar = "Search";
    public const string Atras = "ArrowLeft";
    public const string Abajo = "ChevronDown";
    public const string Arriba = "ChevronUp";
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

    /// <summary>Color de fondo; en modo nocturno pasa por <see cref="Tema.Fondo"/>.</summary>
    public static IBrush C(string hex) => FormatoDron.Color(Tema.Fondo(hex));

    /// <summary>Color de texto o icono; en modo nocturno pasa por <see cref="Tema.Tinta"/>.</summary>
    public static IBrush Tc(string hex) => FormatoDron.Color(Tema.Tinta(hex));

    public static TextBlock T(string texto, double tamano = 14, string color = Texto, FontWeight? peso = null, bool envolver = true)
    {
        return new TextBlock
        {
            Text = texto,
            FontSize = tamano,
            Foreground = Tc(color),
            FontWeight = peso ?? FontWeight.Normal,
            TextWrapping = envolver ? TextWrapping.Wrap : TextWrapping.NoWrap,
            TextTrimming = envolver ? TextTrimming.None : TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    public static LucideIconKind Kind(string nombre) =>
        Enum.TryParse<LucideIconKind>(nombre, out var kind) ? kind : LucideIconKind.CircleQuestionMark;

    public static Viewbox I(string icono, string color, double tamano = 16)
    {
        var lucide = new LucideIcon { Kind = Kind(icono), Size = 24, StrokeWidth = 2, Foreground = Tc(color) };
        return new Viewbox { Width = tamano, Height = tamano, Child = lucide, VerticalAlignment = VerticalAlignment.Center };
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

    // Los colores de estado de la web (StatusBadge): así cada pantalla del escritorio
    // pinta "Pendiente", "Aprobada", "Alta"... igual que la web, sin tocarlas una por una
    private static readonly Dictionary<string, (string Fondo, string Color)> ColoresWeb = Crear();

    private static Dictionary<string, (string Fondo, string Color)> Crear()
    {
        var d = new Dictionary<string, (string Fondo, string Color)>(StringComparer.OrdinalIgnoreCase);
        void Poner((string, string) c, params string[] textos) { foreach (var t in textos) d[t] = c; }
        Poner(("#D1FAE5", "#047857"), "Pagada", "Resuelta", "Completada", "Completado", "Aplicado", "Analizado", "Aprobada",
            "Atendida", "En línea", "Conectado", "Conectada", "Disponible", "Finalizada", "Calidad A", "Sin alerta");
        Poner(("#FFF3E0", "#F16C07"), "En progreso", "En preparación", "En tratamiento", "Entregada", "Con imágenes",
            "Analizando", "Media", "Pendiente de aprobación", "Parcial", "Stock bajo", "Calidad B");
        Poner(("#FFFAD1", "#E6B800"), "Pendiente", "Asignada", "Abierta", "Baja");
        Poner(("#FEE2E2", "#B91C1C"), "Cancelado", "Cancelada", "Anulada", "Agotado", "Suspendido", "Rechazado", "Alta",
            "Devuelta", "Vencida", "Error", "Desconectado", "Con alerta", "Crítica", "Calidad C");
        Poner(("#DBEAFE", "#1D4ED8"), "Programado", "Registrado", "Próximo", "Sublote");
        Poner(("#E8F0E6", "#5A6C5A"), "Inactivo", "Inactiva", "Finalizado", "De baja", "Descartada", "Desconectada", "Sin conexión", "Desactivada");
        return d;
    }

    public static Border Badge(string texto, string fondo, string color, string? icono = null)
    {
        if (ColoresWeb.TryGetValue(texto, out var web)) (fondo, color) = web;
        else if (fondo.Equals("#569058", StringComparison.OrdinalIgnoreCase)) (fondo, color) = ("#D1FAE5", "#047857"); // verde sólido -> verde suave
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
        // Difuminados como en la web: Cancelar y Descartar van en rojo suave
        if (variante != "danger" && texto is "Cancelar" or "Descartar") variante = "cancelar";
        var colorIcono = variante switch
        {
            "primary" => "#047857",
            "outline" => "#0369A1",
            "cancelar" or "rojo" => "#DC2626",
            "danger" => "#FFFFFF",
            _ => Texto,
        };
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
            var boton = Btn(string.Empty, "ghost", "ChevronLeft", clic: atras);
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
        // Barra segmentada en verde difuminado, como la de la web
        return new Border { Background = C("#1A2D7A3E"), CornerRadius = new CornerRadius(12), Padding = new Thickness(4), Child = grid };
    }

    public static Control StatCard(string icono, string etiqueta, Control valor, string? sub = null, string color = "primary")
    {
        var (fondo, tinta) = color switch
        {
            "amber" => ("#FEF3C7", "#B45309"),
            "emerald" => ("#D1FAE5", "#047857"),
            "red" => ("#FEE2E2", "#B91C1C"),
            "blue" => ("#DBEAFE", "#1D4ED8"),
            // Los mismos de la web
            "yellow" => ("#FFF0A0", "#E6B800"),
            "orange" => ("#FFF3E0", "#F16C07"),
            "violet" => ("#EDE9FE", "#6D28D9"),
            "sky" => ("#E0F2FE", "#0369A1"),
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
