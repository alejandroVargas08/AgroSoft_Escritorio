using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Inventario;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Notificaciones;

/// <summary>
/// Alertas como la web: sensores fuera de rango, insumos bajo el mínimo y tareas por vencer,
/// una fila por alerta con el color de su gravedad.
/// </summary>
public class AlertasView : UserControl
{
    private sealed record Alerta(string Tipo, int Severidad, string Origen, string Medicion, string Valor, string Umbral,
        string Comparador, string Fecha, bool Activa, string Icono, string ColorIcono);

    private static readonly CultureInfo Colombia = new("es-CO");
    private const int AvisoDias = 3;
    private const int DiasNormalizadas = 7;

    private readonly StackPanel raiz = new() { Spacing = 0 };
    private List<Alerta> alertas = new();
    private bool cargando = true;
    private string? error;

    public AlertasView()
    {
        Content = raiz;
        Pintar();
        _ = CargarAsync();
    }

    private static string Num(double n) => n.ToString("#,0.##", Colombia);

    private static string Hace(string iso)
    {
        if (!DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var f)) return string.Empty;
        var minutos = (int)Math.Floor((DateTime.UtcNow - f).TotalMinutes);
        if (minutos < 1) return "Hace un momento";
        if (minutos < 60) return $"Hace {minutos} min";
        var horas = minutos / 60;
        if (horas < 24) return $"Hace {horas}h";
        var dias = horas / 24;
        return $"Hace {dias} {(dias == 1 ? "día" : "días")}";
    }

    private static string TextoPlazo(int dias) => dias switch
    {
        < -1 => $"Venció hace {Math.Abs(dias)} días",
        -1 => "Venció ayer",
        0 => "Vence hoy",
        1 => "Vence mañana",
        _ => $"Vence en {dias} días",
    };

    private static string TipoSensor(SensorDto s)
    {
        var t = s.Tipo.ValueKind switch
        {
            JsonValueKind.String => s.Tipo.GetString() ?? string.Empty,
            JsonValueKind.Object when s.Tipo.TryGetProperty("nombre", out var n) => n.GetString() ?? string.Empty,
            _ => string.Empty,
        };
        return $"{t} {s.NombreSensor}".ToLowerInvariant();
    }

    // La medida del sensor y su icono, con los colores del Inicio
    private static (string Medida, string Icono, string Color) Medida(string tipo)
    {
        if (tipo.Contains("temp")) return ("Temperatura", "Thermometer", "#EF4444");
        if (tipo.Contains("hum")) return ("Humedad", "Droplets", "#0EA5E9");
        if (tipo.Contains("ph")) return ("pH", "FlaskConical", "#2D7A3E");
        if (tipo.Contains("uv") || tipo.Contains("ultraviolet")) return ("Índice UV", "Sun", "#F59E0B");
        if (tipo.Contains("lumin") || tipo.Contains("lux") || tipo.Contains("luz")) return ("Luminosidad", "Lightbulb", "#EAB308");
        return ("Otra medida", "TriangleExclamationPoint", "#F16C07");
    }

    private async Task CargarAsync()
    {
        var tAlertas = ApiCliente.GetAsync<List<Anomalia>>("sensor-alertas");
        var tSensores = ApiCliente.GetAsync<List<SensorDto>>("sensores");
        var tStock = ApiCliente.GetAsync<List<Insumo>>("inventario/insumos/bajo-stock-minimo");
        var tActividades = ActividadesService.ListarAsync();

        var rAlertas = await tAlertas;
        var rSensores = await tSensores;
        var rStock = await tStock;
        var rActividades = await tActividades;
        var sensores = rSensores.Dato ?? new List<SensorDto>();
        var lista = new List<Alerta>();

        // Sensores: activas y las normalizadas de la última semana. Alta si se desvía más del 20 %
        var limite = DateTime.UtcNow.AddDays(-DiasNormalizadas);
        foreach (var a in rAlertas.Dato ?? new List<Anomalia>())
        {
            var activa = a.Estado == "activa";
            if (!activa && !(a.Estado == "normalizada" && DateTime.TryParse(a.ResueltaEn, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var r) && r >= limite)) continue;
            var sensor = sensores.FirstOrDefault(s => s.Id == a.SensorId);
            var nombre = sensor?.NombreSensor ?? $"Sensor #{a.SensorId}";
            var desviacion = a.Umbral != 0 ? Math.Abs(a.Valor - a.Umbral) / Math.Abs(a.Umbral) : 0;
            var severidad = desviacion > 0.2 ? 0 : desviacion < 0.05 ? 2 : 1;
            var unidad = string.IsNullOrWhiteSpace(sensor?.Unidad) ? string.Empty : $" {sensor!.Unidad}";
            var (medida, icono, color) = Medida(sensor == null ? nombre.ToLowerInvariant() : TipoSensor(sensor));
            var tipo = a.Tipo.ToLowerInvariant();
            var lado = tipo.StartsWith("min") ? "mín " : tipo.StartsWith("max") ? "máx " : string.Empty;
            var comparador = tipo.StartsWith("min") || (!tipo.StartsWith("max") && a.Valor < a.Umbral) ? "<" : ">";
            lista.Add(new Alerta("sensor", severidad, nombre, medida, Num(a.Valor) + unidad, lado + Num(a.Umbral) + unidad,
                comparador, Hace(a.FechaAlerta), activa, icono, color));
        }

        // Inventario: alta si ya no queda nada
        foreach (var i in rStock.Dato ?? new List<Insumo>())
        {
            var (icono, _, tinta) = IcoInventario.DeInsumo(i.Nombre, string.Empty, false);
            lista.Add(new Alerta("stock", i.StockDisponible <= 0 ? 0 : 1, i.Nombre, "Stock", $"{Num(i.StockDisponible)} {i.UnidadUso}",
                $"{Num(i.StockMinimo)} {i.UnidadUso}", "<", string.Empty, true, icono, tinta));
        }

        // Tareas abiertas que vencen en los próximos días o ya vencieron
        var hoy = DateTime.Today;
        foreach (var act in rActividades.Dato ?? new List<Actividad>())
        {
            if (act.Estado is not ("Pendiente" or "En_progreso")) continue;
            var fecha = Vistas.Cultivos.UiCultivo.FechaLocal(act.Fecha);
            if (fecha == null) continue;
            var dias = (int)Math.Round((fecha.Value.Date - hoy).TotalDays);
            if (dias > AvisoDias) continue;
            var severidad = dias < 0 ? 0 : dias <= 1 ? 1 : 2;
            var color = dias < 0 ? "#DC2626" : dias <= 1 ? "#F16C07" : "#E6B800";
            lista.Add(new Alerta("task", severidad, act.Nombre, "Plazo", TextoPlazo(dias), string.Empty, string.Empty,
                Vistas.Cultivos.UiCultivo.Fecha(act.Fecha), true, "Clock", color));
        }

        // Primero las activas y, dentro de cada grupo, las más graves
        alertas = lista.OrderBy(a => a.Activa ? 0 : 1).ThenBy(a => a.Severidad).ToList();
        error = rAlertas.Ok && rStock.Ok && rActividades.Ok ? null : "No se pudieron cargar las alertas.";
        cargando = false;
        Pintar();
    }

    private void Pintar()
    {
        raiz.Children.Clear();
        var activas = alertas.Count(a => a.Activa);
        var cabecera = UiDron.Cabecera("Alertas", $"{activas} alertas activas", null);
        cabecera.Margin = new Thickness(0, 0, 0, 20);
        raiz.Children.Add(cabecera);

        if (error != null) raiz.Children.Add(UiDron.Aviso(error));
        if (cargando)
        {
            raiz.Children.Add(UiDron.T("Cargando alertas...", 14, UiDron.Muted));
            return;
        }
        if (error == null && alertas.Count == 0)
        {
            raiz.Children.Add(Vistas.Cultivos.UiCultivo.Vacio("CircleCheck", "Sin alertas activas", "Todas las estaciones dentro del rango normal."));
            return;
        }

        var panel = new StackPanel { Spacing = 12 };
        foreach (var a in alertas) panel.Children.Add(Fila(a));
        raiz.Children.Add(panel);
    }

    private static Control Columna(string etiqueta, string valor, string color, FontWeight peso)
    {
        var p = new StackPanel { Spacing = 2 };
        p.Children.Add(UiDron.T(etiqueta.ToUpperInvariant(), 10, UiDron.Muted, null, false));
        var t = UiDron.T(valor, 12, color, peso, false);
        t.TextTrimming = TextTrimming.CharacterEllipsis;
        p.Children.Add(t);
        return p;
    }

    private static Control Fila(Alerta a)
    {
        // Borde y fondo según la gravedad: alta rojo, media naranja, baja amarillo
        var (borde, fondo, etiqueta, fondoEtiqueta, tintaEtiqueta) = a.Severidad switch
        {
            0 => ("#FECACA", "#FEF2F2", "Alta", "#FEE2E2", "#B91C1C"),
            1 => ("#FDE68A", "#80FFF3E0", "Media", "#FFF3E0", "#F16C07"),
            _ => ("#FEF08A", "#99FFFAD1", "Baja", "#FFFAD1", "#E6B800"),
        };

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,*,*,*,Auto"), ColumnSpacing = 12 };
        grid.Children.Add(new Border
        {
            Width = 30,
            Height = 30,
            CornerRadius = new CornerRadius(8),
            Background = UiDron.C("#CCFFFFFF"),
            VerticalAlignment = VerticalAlignment.Center,
            Child = UiDron.I(a.Icono, a.ColorIcono, 14),
        });
        var columnas = new[]
        {
            Columna(a.Tipo == "sensor" ? "Estación" : "Origen", a.Origen, UiDron.Texto, FontWeight.SemiBold),
            Columna("Medición", a.Medicion, UiDron.Texto, FontWeight.SemiBold),
            Columna(a.Umbral.Length > 0 ? "Valor vs Umbral" : "Valor",
                a.Umbral.Length > 0 ? $"{a.Valor} {a.Comparador} {a.Umbral}" : a.Valor, "#B91C1C", FontWeight.SemiBold),
            Columna("Fecha", a.Fecha.Length > 0 ? a.Fecha : "—", UiDron.Muted, FontWeight.Normal),
        };
        for (var c = 0; c < columnas.Length; c++)
        {
            columnas[c].VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(columnas[c], c + 1);
            grid.Children.Add(columnas[c]);
        }
        var chip = new Border
        {
            Width = 84,
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(8, 4),
            Background = UiDron.C(a.Activa ? fondoEtiqueta : UiDron.MutedFondo),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = a.Activa ? etiqueta : "Normalizada",
                FontSize = 11,
                FontWeight = FontWeight.SemiBold,
                Foreground = UiDron.Tc(a.Activa ? tintaEtiqueta : UiDron.Muted),
                HorizontalAlignment = HorizontalAlignment.Center,
            },
        };
        Grid.SetColumn(chip, 5);
        grid.Children.Add(chip);

        return new Border
        {
            Background = UiDron.C(fondo),
            BorderBrush = UiDron.C(borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16),
            Child = grid,
        };
    }
}
