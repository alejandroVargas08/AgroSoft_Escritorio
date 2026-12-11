using System;
using System.Globalization;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Inicio;

public static class IcoInicio
{
    public const string Tareas = "ClipboardList";
    public const string Reloj = "Clock";
    public const string Estrella = "Star";
    public const string Termometro = "Thermometer";
    public const string Gota = "Droplet";
    public const string Sol = "Sun";
    public const string Devolver = "RotateCcw";
    public const string AlertaCirculo = "CircleExclamationPoint";
    public const string Paquete = "Package";
    public const string Radio = "Radio";
    public const string Usuarios = "Users";
    public const string Dinero = "DollarSign";
    public const string UsuarioCheck = "UserCheck";
    public const string Escudo = "Shield";
    public const string Birrete = "GraduationCap";
    public const string Ajustes = "Settings";
}

public static class UiInicio
{
    private static readonly CultureInfo Colombia = new("es-CO");

    public static string Hoy() => DateTime.Now.ToString("dddd, d 'de' MMMM", Colombia);

    public static string Numero(double valor, int decimales = 1) =>
        valor.ToString(decimales == 0 ? "#,##0" : "#,##0." + new string('#', decimales), Colombia);

    public static string Pesos(double valor) => "$ " + valor.ToString("#,##0", Colombia);

    public static string FechaCorta(string? valor) =>
        DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var f)
            ? f.ToLocalTime().ToString("dd MMM yyyy", Colombia)
            : "—";

    public static string HaceCuanto(string iso)
    {
        if (!DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var f)) return string.Empty;
        var diferencia = DateTime.UtcNow - f;
        var horas = (int)Math.Floor(diferencia.TotalHours);
        if (horas < 1) return "Hace un momento";
        if (horas < 24) return $"Hace {horas}h";
        return $"Hace {(int)Math.Floor(diferencia.TotalDays)}d";
    }

    public static string Lux(double v)
    {
        if (v >= 100000) return $"{Math.Round(v / 1000)} klx";
        if (v >= 1000) return (v / 1000).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " klx";
        return $"{Numero(v, 0)} lx";
    }

    public static string NivelLuz(double v)
    {
        var hora = DateTime.Now.Hour;
        if (hora < 6 || hora >= 18) return "Noche";
        return v <= 1000 ? "Oscuro" : v <= 10000 ? "Nublado" : v <= 50000 ? "Luz media" : "Pleno sol";
    }

    public static (string Fondo, string Color) FondoUv(double indice) => indice switch
    {
        <= 0 => ("#F3F4F6", "#1A2E1A"),
        <= 2 => ("#EBF3ED", "#1A2E1A"),
        <= 5 => ("#FFF3E0", "#1A2E1A"),
        <= 7 => ("#FFF3E0", "#1A2E1A"),
        _ => ("#FEE2E2", "#1A2E1A"),
    };

    public static string NivelUv(double uv) =>
        uv <= 2 ? "Bajo" : uv <= 5 ? "Moderado" : uv <= 7 ? "Alto" : uv <= 10 ? "Muy alto" : "Extremo";

    public static Border EstadoTarea(string estado) => estado switch
    {
        // Los colores de la web: asignada amarillo pollo, en curso naranja, aprobada verde, devuelta rojo
        "ASIGNADA" => UiDron.Badge("Asignada", "#FFFAD1", "#E6B800"),
        "EN_PROGRESO" => UiDron.Badge("En progreso", "#FFF3E0", "#F16C07"),
        "ENTREGADA" => UiDron.Badge("Entregada", "#FFF3E0", "#F16C07"),
        "APROBADA" => UiDron.Badge("Aprobada", "#D1FAE5", "#047857"),
        "DEVUELTA" => UiDron.Badge("Devuelta", "#FEE2E2", "#B91C1C"),
        "ANALIZADO" => UiDron.Badge("Analizado", "#569058", "#FFFFFF"),
        _ => UiDron.Badge(estado, UiDron.MutedFondo, UiDron.Muted),
    };

    public static Control Saludo(string titulo)
    {
        var panel = new StackPanel { Spacing = 4, Margin = new Thickness(0, 0, 0, 8) };
        panel.Children.Add(UiDron.T(titulo, 24, UiDron.Texto, FontWeight.Bold));
        panel.Children.Add(UiDron.T(Hoy(), 14, UiDron.Muted));
        return panel;
    }

    public static StackPanel TituloTarjeta(string texto, string? icono = null, double tamano = 16, string? colorIcono = null)
    {
        var fila = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 12) };
        if (icono != null) fila.Children.Add(UiDron.I(icono, colorIcono ?? UiDron.Primario, 16));
        fila.Children.Add(UiDron.T(texto, tamano, UiDron.Texto, FontWeight.SemiBold));
        return fila;
    }

    public static T Clic<T>(T control, Action accion) where T : Control
    {
        control.Cursor = new Cursor(StandardCursorType.Hand);
        control.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
        {
            if (e.InitialPressMouseButton == MouseButton.Left) accion();
        }, RoutingStrategies.Bubble);
        return control;
    }

    public static Control Stat(string icono, string etiqueta, string valor, string color, string? sub = null, Action? clic = null)
    {
        var tarjeta = UiDron.StatCard(icono, etiqueta, UiDron.T(valor, 18, UiDron.Texto, FontWeight.Bold), sub, color);
        return clic == null ? tarjeta : Clic(tarjeta, clic);
    }

    public static Control Vacio(string texto)
    {
        var t = UiDron.T(texto, 14, UiDron.Muted);
        t.HorizontalAlignment = HorizontalAlignment.Center;
        t.TextAlignment = TextAlignment.Center;
        t.Margin = new Thickness(0, 24);
        return t;
    }

    public static Border Caja(Control hijo, string fondo, double radio = 12, double relleno = 12, string? borde = null) => new()
    {
        Background = UiDron.C(fondo),
        BorderBrush = borde == null ? null : UiDron.C(borde),
        BorderThickness = new Thickness(borde == null ? 0 : 1),
        CornerRadius = new CornerRadius(radio),
        Padding = new Thickness(relleno),
        Child = hijo,
    };

    public static Border Acceso(string icono, string texto, Action clic, bool vertical)
    {
        var contenido = new StackPanel
        {
            Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal,
            Spacing = vertical ? 6 : 8,
            HorizontalAlignment = vertical ? HorizontalAlignment.Center : HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var ico = UiDron.I(icono, UiDron.Primario, 18);
        ico.HorizontalAlignment = vertical ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        contenido.Children.Add(ico);
        var t = UiDron.T(texto, vertical ? 12 : 14, UiDron.Texto, vertical ? FontWeight.SemiBold : FontWeight.Medium);
        if (vertical)
        {
            t.TextAlignment = TextAlignment.Center;
            t.HorizontalAlignment = HorizontalAlignment.Center;
        }
        contenido.Children.Add(t);

        var normal = UiDron.C(UiDron.MutedFondo);
        var encima = UiDron.C("#1A2D7A3E");
        var caja = new Border
        {
            Background = normal,
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12),
            Child = contenido,
        };
        caja.PointerEntered += (_, _) => caja.Background = encima;
        caja.PointerExited += (_, _) => caja.Background = normal;
        return Clic(caja, clic);
    }
}

