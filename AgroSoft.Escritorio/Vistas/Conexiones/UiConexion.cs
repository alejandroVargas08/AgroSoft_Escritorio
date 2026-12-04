using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Conexiones;

public static class IcoConexion
{
    public const string Termometro = "Thermometer";
    public const string Wifi = "Wifi";
    public const string Sol = "Sun";
    public const string Radio = "Radio";
    public const string Red = "Network";
    public const string Ruta = "Cable";
    public const string FlechaArriba = "ArrowUp";
    public const string FlechaAbajo = "ArrowDown";
    public const string Menos = "Minus";
    public const string Ojo = "Eye";
    public const string Descargar = "Download";
    public const string PlayCirculo = "CirclePlay";
}

public class Anomalia
{
    public AlertaSensor Alerta { get; init; } = new();
    public SensorIot? Sensor { get; init; }
    public string Ubicacion { get; init; } = string.Empty;
    public DateTime Fecha { get; init; }
    public bool Resuelta { get; set; }

    public string Medida => Sensor?.Medida ?? "otro";
    public string SensorNombre => Sensor?.Nombre ?? $"Sensor {Alerta.SensorId}";
    public string Unidad => Sensor?.Unidad ?? string.Empty;
    public int Decimales => Sensor?.Decimales ?? 1;

    public string Nivel =>
        Math.Abs(Alerta.Valor) < 0.0001 ? "Nula"
        : string.Equals(Alerta.Tipo, "MAXIMO", StringComparison.OrdinalIgnoreCase) ? "Muy alto"
        : "Muy bajo";

    public string Titulo
    {
        get
        {
            var nombre = UiConexion.NombreMedida(Medida, Sensor);
            var femenino = Medida is "temperatura" or "humedad" or "humedad_suelo" or "luminosidad" or "uv";
            return Nivel switch
            {
                "Nula" => $"{nombre} nula",
                "Muy alto" => $"{nombre} muy {(femenino ? "alta" : "alto")}",
                _ => $"{nombre} muy {(femenino ? "baja" : "bajo")}",
            };
        }
    }

    public string Valor => UiConexion.ConUnidad(Alerta.Valor, Decimales, Unidad);

    public string Rango => Sensor?.ValorMinimoSensor is double min && Sensor.ValorMaximoSensor is double max
        ? $"{UiCultivo.Numero(min, Decimales)} – {UiCultivo.Numero(max, Decimales)} {UiConexion.Unidad(Unidad)}".TrimEnd()
        : "—";

    public string Estado => Resuelta ? "Resuelta" : "Activa";
}

public static class UiConexion
{
    private static readonly CultureInfo Colombia = new("es-CO");

    public static string NombreMedida(string medida, SensorDto? sensor = null) => medida switch
    {
        "temperatura" => "Temperatura",
        "humedad" => "Humedad",
        "humedad_suelo" => "Humedad del suelo",
        "luminosidad" => "Luminosidad",
        "ph" => "pH",
        "uv" => "Radiación UV",
        _ => sensor?.Tipo.ValueKind == System.Text.Json.JsonValueKind.String ? sensor.Tipo.GetString() ?? "Sensor" : "Sensor",
    };

    public static string Unidad(string? unidad) => unidad switch
    {
        null => string.Empty,
        "C" or "°c" or "celsius" => "°C",
        _ => unidad,
    };

    public static string ConUnidad(double valor, int decimales, string? unidad)
    {
        var u = Unidad(unidad);
        var numero = UiCultivo.Numero(valor, decimales);
        return u.Length == 0 ? numero : u == "%" ? $"{numero} %" : $"{numero} {u}";
    }

    public static string Icono(string medida) => medida switch
    {
        "temperatura" => IcoConexion.Termometro,
        "humedad" => Ico.Gotas,
        "humedad_suelo" => Ico.Brote,
        "luminosidad" or "uv" => IcoConexion.Sol,
        _ => Ico.Barras,
    };

    public static (string Fondo, string Tinta) ColorMedida(string medida) => medida switch
    {
        "temperatura" => ("#FFF1E6", "#EA580C"),
        "humedad" => ("#EFF6FF", "#2563EB"),
        "humedad_suelo" => ("#ECFDF5", "#047857"),
        "luminosidad" or "uv" => ("#FEF9C3", "#CA8A04"),
        _ => (UiDron.MutedFondo, UiDron.Muted),
    };

    public static string ColorSerie(string medida) => medida switch
    {
        "temperatura" => "#EA580C",
        "humedad" => "#3B82F6",
        "humedad_suelo" => "#0D9488",
        "luminosidad" or "uv" => "#F59E0B",
        _ => UiDron.Primario,
    };

    public static Border BadgeTipo(string medida, SensorDto? sensor = null)
    {
        var (fondo, tinta) = ColorMedida(medida);
        return UiDron.Badge(NombreMedida(medida, sensor), fondo, tinta, Icono(medida));
    }

    public static Border BadgeNivel(string nivel) => nivel switch
    {
        "Muy alto" => UiDron.Badge("Muy alto", "#FEE2E2", "#B91C1C", IcoConexion.FlechaArriba),
        "Muy bajo" => UiDron.Badge("Muy bajo", "#DBEAFE", "#1D4ED8", IcoConexion.FlechaAbajo),
        _ => UiDron.Badge("Nula", "#F3F4F6", "#4B5563", IcoConexion.Menos),
    };

    public static Border BadgeEstado(bool resuelta) => resuelta
        ? UiDron.Badge("Resuelta", "#DCFCE7", "#15803D")
        : UiDron.Badge("Activa", "#FEE2E2", "#B91C1C");

    public static Border BadgeProtocolo(string? protocolo)
    {
        var http = (protocolo ?? string.Empty).StartsWith("HTTP", StringComparison.OrdinalIgnoreCase);
        return http
            ? UiDron.Badge("HTTP", "#DBEAFE", "#1D4ED8")
            : UiDron.Badge("MQTT", "#DCFCE7", "#15803D");
    }

    public static TextBlock Codigo(string texto)
    {
        var t = UiDron.T(texto, 12, UiDron.Primario, FontWeight.Bold, false);
        t.FontFamily = new FontFamily("Consolas, Menlo, monospace");
        return t;
    }

    public static string Hace(string? fecha)
    {
        var f = ConexionesService.FechaLocal(fecha);
        if (f == null) return "Sin lecturas";
        var d = DateTime.Now - f.Value;
        if (d.TotalSeconds < 0) d = TimeSpan.Zero;
        if (d.TotalSeconds < 60) return $"Hace {(int)d.TotalSeconds} s";
        if (d.TotalMinutes < 60) return $"Hace {(int)d.TotalMinutes} min";
        if (d.TotalHours < 24) return $"Hace {(int)d.TotalHours} h";
        return $"Hace {(int)d.TotalDays} d";
    }

    public static string Hora(DateTime fecha) => fecha.ToString("hh:mm tt", Colombia);

    public static string Dia(DateTime fecha) => fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    public static string Ubicacion(SensorDto? sensor, IReadOnlyDictionary<int, string> lotes, IReadOnlyDictionary<int, string> sublotes)
    {
        if (sensor == null) return "—";
        var lote = sensor.LoteId is int l && lotes.TryGetValue(l, out var nl) ? nl : sensor.LoteId is int l2 ? $"Lote {l2}" : "Sin lote";
        return sensor.SubLoteId is int s && sublotes.TryGetValue(s, out var ns) ? $"{lote} · {ns}" : lote;
    }

    public static Control Leyenda(IEnumerable<(string Texto, string Color)> elementos, double tamano = 13)
    {
        var panel = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, ItemSpacing = 16, LineSpacing = 6 };
        foreach (var (texto, color) in elementos)
        {
            var punto = new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Background = UiDron.C(color), VerticalAlignment = VerticalAlignment.Center };
            panel.Children.Add(UiDron.Fila(6, punto, UiDron.T(texto, tamano, color, FontWeight.Medium, false)));
        }
        return panel;
    }

    public static Control Tarjeta(string titulo, string? subtitulo, Control contenido, params Control[] acciones)
    {
        var panel = new StackPanel { Spacing = 16 };
        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var textos = new StackPanel { Spacing = 2 };
        textos.Children.Add(UiDron.T(titulo, 17, UiDron.Texto, FontWeight.Bold));
        if (!string.IsNullOrEmpty(subtitulo)) textos.Children.Add(UiDron.T(subtitulo, 12, UiDron.Muted));
        cabecera.Children.Add(textos);
        if (acciones.Length > 0)
        {
            var fila = new WrapPanel { ItemSpacing = 8, LineSpacing = 8, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
            foreach (var a in acciones) fila.Children.Add(a);
            Grid.SetColumn(fila, 1);
            cabecera.Children.Add(fila);
        }
        panel.Children.Add(cabecera);
        panel.Children.Add(contenido);
        return UiDron.Card(panel, new Thickness(20));
    }

    public static Control Indicador(string icono, string fondo, string tinta, string etiqueta, string valor, Control? extra = null)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        grid.Children.Add(new Border
        {
            Background = UiDron.C(fondo),
            CornerRadius = new CornerRadius(10),
            Width = 40,
            Height = 40,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 14, 0),
            Child = UiDron.I(icono, tinta, 20),
        });
        var textos = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 1 };
        textos.Children.Add(UiDron.T(etiqueta, 12, UiDron.Muted));
        textos.Children.Add(UiDron.T(valor, 20, UiDron.Texto, FontWeight.Bold, false));
        if (extra != null) textos.Children.Add(extra);
        Grid.SetColumn(textos, 1);
        grid.Children.Add(textos);
        return UiDron.Card(grid, new Thickness(16));
    }

    public static void Quitar(Control control)
    {
        switch (control.Parent)
        {
            case Panel p:
                p.Children.Remove(control);
                break;
            case Decorator d:
                d.Child = null;
                break;
            case ContentControl cc:
                cc.Content = null;
                break;
        }
    }
}
