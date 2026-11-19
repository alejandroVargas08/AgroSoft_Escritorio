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
    public const string Tareas = "M9 2 H15 A1 1 0 0 1 16 3 V5 A1 1 0 0 1 15 6 H9 A1 1 0 0 1 8 5 V3 A1 1 0 0 1 9 2 Z M16 4 H18 A2 2 0 0 1 20 6 V20 A2 2 0 0 1 18 22 H6 A2 2 0 0 1 4 20 V6 A2 2 0 0 1 6 4 H8 M12 11 H16 M12 16 H16 M8 11 H8.01 M8 16 H8.01";
    public const string Reloj = "M2 12 A10 10 0 1 0 22 12 A10 10 0 1 0 2 12 Z M12 6 V12 L16 14";
    public const string Estrella = "M11.525 2.295 A0.53 0.53 0 0 1 12.475 2.295 L14.785 6.974 A2.123 2.123 0 0 0 16.379 8.133 L21.545 8.889 A0.53 0.53 0 0 1 21.839 9.794 L18.103 13.432 A2.123 2.123 0 0 0 17.493 15.311 L18.375 20.451 A0.53 0.53 0 0 1 17.606 21.01 L12.987 18.582 A2.122 2.122 0 0 0 11.013 18.582 L6.395 21.01 A0.53 0.53 0 0 1 5.626 20.451 L6.507 15.312 A2.122 2.122 0 0 0 5.897 13.432 L2.161 9.795 A0.53 0.53 0 0 1 2.455 8.889 L7.62 8.133 A2.123 2.123 0 0 0 9.215 6.974 Z";
    public const string Termometro = "M14 4 V14.54 A4 4 0 1 1 10 14.54 V4 A2 2 0 0 1 14 4 Z";
    public const string Gota = "M12 22 A7 7 0 0 0 19 15 C19 13 18 11.1 16 9.5 C14 7.9 12.5 5.5 12 3 C11.5 5.5 10 7.9 8 9.5 C6 11.1 5 13 5 15 A7 7 0 0 0 12 22 Z";
    public const string Sol = "M8 12 A4 4 0 1 0 16 12 A4 4 0 1 0 8 12 Z M12 2 V4 M12 20 V22 M4.93 4.93 L6.34 6.34 M17.66 17.66 L19.07 19.07 M2 12 H4 M20 12 H22 M6.34 17.66 L4.93 19.07 M19.07 4.93 L17.66 6.34";
    public const string Devolver = "M3 12 A9 9 0 1 0 12 3 A9.75 9.75 0 0 0 5.26 5.74 L3 8 M3 3 V8 H8";
    public const string AlertaCirculo = "M2 12 A10 10 0 1 0 22 12 A10 10 0 1 0 2 12 Z M12 8 V12 M12 16 H12.01";
    public const string Paquete = "M11 21.73 A2 2 0 0 0 13 21.73 L20 17.73 A2 2 0 0 0 21 16 V8 A2 2 0 0 0 20 6.27 L13 2.27 A2 2 0 0 0 11 2.27 L4 6.27 A2 2 0 0 0 3 8 V16 A2 2 0 0 0 4 17.73 Z M12 22 V12 M3.29 7 L12 12 L20.71 7 M7.5 4.27 L16.5 9.42";
    public const string Radio = "M4.9 19.1 C1 15.2 1 8.8 4.9 4.9 M7.8 16.2 C5.5 13.9 5.5 10.1 7.8 7.8 M10 12 A2 2 0 1 0 14 12 A2 2 0 1 0 10 12 Z M16.2 7.8 C18.5 10.1 18.5 13.9 16.2 16.2 M19.1 4.9 C23 8.8 23 15.1 19.1 19.1";
    public const string Usuarios = "M16 21 V19 A4 4 0 0 0 12 15 H6 A4 4 0 0 0 2 19 V21 M5 7 A4 4 0 1 0 13 7 A4 4 0 1 0 5 7 Z M22 21 V19 A4 4 0 0 0 19 15.13 M16 3.13 A4 4 0 0 1 16 10.88";
    public const string Dinero = "M12 2 V22 M17 5 H9.5 A3.5 3.5 0 0 0 9.5 12 H14.5 A3.5 3.5 0 0 1 14.5 19 H6";
    public const string UsuarioCheck = "M16 21 V19 A4 4 0 0 0 12 15 H6 A4 4 0 0 0 2 19 V21 M5 7 A4 4 0 1 0 13 7 A4 4 0 1 0 5 7 Z M16 11 L18 13 L22 9";
    public const string Escudo = "M20 13 C20 18 16.5 20.5 12.34 21.95 A1 1 0 0 1 11.67 21.94 C7.5 20.5 4 18 4 13 V6 A1 1 0 0 1 5 5 C7 5 9.5 3.8 11.24 2.28 A1.17 1.17 0 0 1 12.76 2.28 C14.51 3.81 17 5 19 5 A1 1 0 0 1 20 6 Z";
    public const string Birrete = "M21.42 10.922 A1 1 0 0 0 21.401 9.083 L12.83 5.18 A2 2 0 0 0 11.17 5.18 L2.6 9.08 A1 1 0 0 0 2.6 10.91 L11.17 14.82 A2 2 0 0 0 12.83 14.82 Z M22 10 V16 M6 12.5 V16 A6 3 0 0 0 18 16 V12.5";
    public const string Ajustes = "M12.22 2 H11.78 A2 2 0 0 0 9.78 4 V4.18 A2 2 0 0 1 8.78 5.91 L8.35 6.16 A2 2 0 0 1 6.35 6.16 L6.2 6.08 A2 2 0 0 0 3.47 6.81 L3.25 7.19 A2 2 0 0 0 3.98 9.92 L4.13 10.02 A2 2 0 0 1 5.13 11.74 V12.25 A2 2 0 0 1 4.13 13.99 L3.98 14.08 A2 2 0 0 0 3.25 16.81 L3.47 17.19 A2 2 0 0 0 6.2 17.92 L6.35 17.84 A2 2 0 0 1 8.35 17.84 L8.78 18.09 A2 2 0 0 1 9.78 19.82 V20 A2 2 0 0 0 11.78 22 H12.22 A2 2 0 0 0 14.22 20 V19.82 A2 2 0 0 1 15.22 18.09 L15.65 17.84 A2 2 0 0 1 17.65 17.84 L17.8 17.92 A2 2 0 0 0 20.53 17.19 L20.75 16.8 A2 2 0 0 0 20.02 14.07 L19.87 13.99 A2 2 0 0 1 18.87 12.26 V11.75 A2 2 0 0 1 19.87 10.01 L20.02 9.92 A2 2 0 0 0 20.75 7.19 L20.53 6.81 A2 2 0 0 0 17.8 6.08 L17.65 6.16 A2 2 0 0 1 15.65 6.16 L15.22 5.91 A2 2 0 0 1 14.22 4.18 V4 A2 2 0 0 0 12.22 2 Z M9 12 A3 3 0 1 0 15 12 A3 3 0 1 0 9 12 Z";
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
        "ASIGNADA" => UiDron.Badge("Asignada", "#DBEAFE", "#1D4ED8"),
        "EN_PROGRESO" => UiDron.Badge("En progreso", "#FFF3E0", "#F16C07"),
        "ENTREGADA" => UiDron.Badge("Entregada", "#FFF3E0", "#F16C07"),
        "APROBADA" => UiDron.Badge("Aprobada", "#569058", "#FFFFFF"),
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

    public static StackPanel TituloTarjeta(string texto, string? icono = null, double tamano = 16)
    {
        var fila = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 12) };
        if (icono != null) fila.Children.Add(UiDron.I(icono, UiDron.Primario, 16));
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

