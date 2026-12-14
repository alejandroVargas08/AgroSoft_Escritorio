using System;
using System.Collections.Generic;
using System.Globalization;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Conexiones;

public class SensorDetalleWindow : VentanaModal
{
    private readonly SensorDto sensor;
    private readonly StackPanel zonaLecturas = new() { Spacing = 12 };
    private readonly StackPanel zonaAlertas = new() { Spacing = 12 };
    private readonly StackPanel zonaPrueba = new() { Spacing = 8 };
    private readonly Button btnProbar;
    private bool probando;
    private readonly Button? btnEliminar;
    private bool confirmando;
    private bool eliminando;

    public SensorDetalleWindow(SensorDto sensor, bool puedeGestionar) : base(sensor.Nombre)
    {
        this.sensor = sensor;
        Width = 640;

        Cuerpo.Children.Add(Info());

        // RF28: probar la conexión del sensor en vivo
        btnProbar = UiDron.Btn("Probar conexión", "outline", Ico.Satelite, true, () => _ = ProbarAsync());
        btnProbar.HorizontalAlignment = HorizontalAlignment.Left;
        Cuerpo.Children.Add(btnProbar);
        Cuerpo.Children.Add(zonaPrueba);
        Cuerpo.Children.Add(UiDron.T("Lecturas recientes", 14, UiDron.Texto, FontWeight.SemiBold));
        zonaLecturas.Children.Add(UiDron.T("Cargando lecturas...", 12, UiDron.Muted));
        Cuerpo.Children.Add(zonaLecturas);
        Cuerpo.Children.Add(UiDron.T("Alertas", 14, UiDron.Texto, FontWeight.SemiBold));
        zonaAlertas.Children.Add(UiDron.T("Cargando alertas...", 12, UiDron.Muted));
        Cuerpo.Children.Add(zonaAlertas);

        if (puedeGestionar)
        {
            btnEliminar = UiDron.Btn("Eliminar sensor", "rojo", Ico.Basura, true, () => _ = EliminarAsync());
            btnEliminar.HorizontalAlignment = HorizontalAlignment.Left;
            Cuerpo.Children.Add(btnEliminar);
        }

        _ = CargarAsync();
    }

    private Control Info()
    {
        var tipo = sensor.Tipo.ValueKind == JsonValueKind.String ? sensor.Tipo.GetString() ?? sensor.Medida : sensor.Medida;
        var destino = sensor.Protocolo == "HTTP" ? sensor.EndpointUrl : sensor.MqttTopic;
        var rango = sensor.ValorMinimoSensor is double min && sensor.ValorMaximoSensor is double max
            ? $"{UiCultivo.Numero(min, 1)} – {UiCultivo.Numero(max, 1)} {sensor.Unidad}"
            : "—";
        var actual = sensor.UltimoValor is double v ? $"{UiCultivo.Numero(v, sensor.Decimales ?? 1)} {sensor.Unidad}" : "—";

        return UiDron.Rejilla(3, 8, new Control[]
        {
            UiDron.Dato("Tipo", tipo),
            UiDron.Dato("Protocolo", sensor.Protocolo ?? "—"),
            UiDron.Dato("Estado", sensor.EnLinea ? "Conectado" : "Desconectado"),
            UiDron.Dato("Valor actual", actual),
            UiDron.Dato("Rango operativo", rango),
            UiDron.Dato("Última medición", UiDron.FechaHora(sensor.UltimaMedicion)),
            UiDron.Dato(sensor.Protocolo == "HTTP" ? "Endpoint" : "Tópico MQTT", string.IsNullOrWhiteSpace(destino) ? "—" : destino),
        });
    }

    private async Task CargarAsync()
    {
        var tLecturas = ConexionesService.LecturasAsync(sensor.Id);
        var tAlertas = ConexionesService.AlertasAsync(sensor.Id);
        var rLecturas = await tLecturas;
        var rAlertas = await tAlertas;

        PintarLecturas(rLecturas);
        PintarAlertas(rAlertas);
    }

    private void PintarLecturas(RespuestaApi<List<LecturaSensor>> r)
    {
        zonaLecturas.Children.Clear();
        if (!r.Ok)
        {
            zonaLecturas.Children.Add(UiDron.T(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron cargar las lecturas." : r.Mensaje, 12, "#DC2626"));
            return;
        }

        var lecturas = (r.Dato ?? new List<LecturaSensor>()).OrderBy(l => l.FechaLectura, StringComparer.Ordinal).TakeLast(60).ToList();
        zonaLecturas.Children.Add(Linea(lecturas.Select(l => l.Numero).Where(n => n.HasValue).Select(n => n!.Value).ToList(), sensor.Unidad));

        if (lecturas.Count == 0) return;
        var filas = lecturas.AsEnumerable().Reverse().Take(8).Select(l => new Control[]
        {
            UiCultivo.Celda(UiDron.FechaHora(l.FechaLectura)),
            UiCultivo.Celda(l.Valor, UiDron.Texto, FontWeight.Bold),
            UiCultivo.Celda(l.Unidad),
        }).ToList();
        zonaLecturas.Children.Add(UiCultivo.Tabla(new[] { "Fecha", "Valor", "Unidad" }, "*,Auto,Auto", filas, relleno: 10));
    }

    private void PintarAlertas(RespuestaApi<List<AlertaSensor>> r)
    {
        zonaAlertas.Children.Clear();
        if (!r.Ok)
        {
            zonaAlertas.Children.Add(UiDron.T(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron cargar las alertas." : r.Mensaje, 12, "#DC2626"));
            return;
        }

        var alertas = (r.Dato ?? new List<AlertaSensor>()).OrderByDescending(a => a.FechaAlerta, StringComparer.Ordinal).Take(5).ToList();
        if (alertas.Count == 0)
        {
            zonaAlertas.Children.Add(UiDron.T("Este sensor no tiene alertas registradas.", 12, UiDron.Muted));
            return;
        }

        var filas = alertas.Select(a => new Control[]
        {
            UiCultivo.Celda(UiDron.FechaHora(a.FechaAlerta)),
            UiCultivo.Celda(UiCultivo.Numero(a.Valor, 2), "#B91C1C", FontWeight.Bold),
            UiCultivo.Celda(UiCultivo.Numero(a.Umbral, 2)),
            UiCultivo.Celda(a.Tipo),
        }).ToList();
        zonaAlertas.Children.Add(UiCultivo.Tabla(new[] { "Fecha", "Valor", "Umbral", "Tipo" }, "*,Auto,Auto,Auto", filas, relleno: 10));
    }

    private static Control Linea(List<double> valores, string? unidad)
    {
        if (valores.Count < 2) return UiDron.T("Aún no hay suficientes lecturas para graficar.", 12, UiDron.Muted);

        const double ancho = 580;
        const double alto = 100;
        var min = valores.Min();
        var max = valores.Max();
        var rango = max - min < 1e-9 ? 1 : max - min;

        var ruta = new StringBuilder();
        for (var i = 0; i < valores.Count; i++)
        {
            var x = ancho * i / (valores.Count - 1);
            var y = alto - (valores[i] - min) / rango * (alto - 8) - 4;
            ruta.Append(i == 0 ? "M " : " L ")
                .Append(x.ToString("0.##", CultureInfo.InvariantCulture)).Append(' ')
                .Append(y.ToString("0.##", CultureInfo.InvariantCulture));
        }

        var linea = new Path
        {
            Data = Geometry.Parse(ruta.ToString()),
            Stroke = UiDron.Tc(UiDron.Primario),
            StrokeThickness = 2,
            StrokeJoin = PenLineJoin.Round,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };

        var panel = new StackPanel { Spacing = 6 };
        panel.Children.Add(new Border
        {
            Background = UiDron.C("#0D2D7A3E"),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            Child = new Grid { Height = alto, Children = { linea } },
        });
        panel.Children.Add(UiDron.T($"Mín {UiCultivo.Numero(min, 2)} · Máx {UiCultivo.Numero(max, 2)} {unidad} · {valores.Count} lecturas", 11, UiDron.Muted));
        return panel;
    }

    /// <summary>
    /// Prueba la conexión: un sensor HTTP se llama directamente; uno MQTT (o
    /// HTTP que no responde) se juzga por la última lectura que llegó al
    /// servidor, comparada con el tiempo de vida (TTL) de su tipo.
    /// </summary>
    private async Task ProbarAsync()
    {
        if (probando) return;
        probando = true;
        btnProbar.IsEnabled = false;
        TextoBoton(btnProbar, "Probando...");
        zonaPrueba.Children.Clear();

        try
        {
            var tSensor = ApiCliente.GetAsync<SensorDto>($"sensores/{sensor.Id}");
            var tLecturas = ConexionesService.LecturasAsync(sensor.Id);
            var tTipos = ConexionesService.TiposAsync();
            var actual = (await tSensor).Dato ?? sensor;
            var lecturas = (await tLecturas).Dato ?? new List<LecturaSensor>();
            var ttl = (await tTipos).Dato?.FirstOrDefault(t => t.Id == actual.TipoSensorId)?.TtlMinutos ?? 15;
            if (ttl <= 0) ttl = 15;

            bool? endpointOk = null;
            if (actual.Protocolo == "HTTP" && !string.IsNullOrWhiteSpace(actual.EndpointUrl))
            {
                var (ok, detalle) = await ProbarEndpointAsync(actual.EndpointUrl!);
                endpointOk = ok;
                zonaPrueba.Children.Add(UiDron.Aviso(detalle, ok ? "exito" : "error", icono: ok ? Ico.CheckCirculo : Ico.XCirculo));
            }

            var ultima = lecturas
                .Select(l => UiCultivo.FechaLocal(l.FechaLectura))
                .Where(f => f.HasValue)
                .Select(f => f!.Value)
                .DefaultIfEmpty(UiCultivo.FechaLocal(actual.UltimaMedicion) ?? DateTime.MinValue)
                .Max();

            if (ultima == DateTime.MinValue)
            {
                zonaPrueba.Children.Add(UiDron.Aviso(
                    $"Sin respuesta: el servidor nunca ha recibido una lectura de este sensor. {QueRevisar(actual)}",
                    endpointOk == true ? "aviso" : "error", icono: Ico.Alerta));
            }
            else
            {
                var hace = DateTime.Now - ultima;
                var recibiendo = hace.TotalMinutes <= ttl;
                var texto = recibiendo
                    ? $"Conectado: la última lectura llegó hace {Hace(hace)} (se espera una cada {ttl} min como máximo)."
                    : $"Sin datos recientes: la última lectura llegó hace {Hace(hace)} y se espera una cada {ttl} min. {QueRevisar(actual)}";
                zonaPrueba.Children.Add(UiDron.Aviso(texto, recibiendo ? "exito" : "aviso", icono: recibiendo ? Ico.CheckCirculo : Ico.Alerta));
            }
        }
        catch (Exception ex)
        {
            zonaPrueba.Children.Add(UiDron.Aviso($"No se pudo hacer la prueba: {ex.Message}", "error", icono: Ico.XCirculo));
        }
        finally
        {
            probando = false;
            btnProbar.IsEnabled = true;
            TextoBoton(btnProbar, "Probar conexión");
        }
    }

    private static async Task<(bool Ok, string Detalle)> ProbarEndpointAsync(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return (false, $"El endpoint \"{url}\" no es una dirección válida.");
        using var cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var reloj = Stopwatch.StartNew();
        try
        {
            using var r = await cliente.GetAsync(uri);
            reloj.Stop();
            var codigo = (int)r.StatusCode;
            return r.IsSuccessStatusCode
                ? (true, $"El endpoint respondió (HTTP {codigo}) en {reloj.ElapsedMilliseconds} ms.")
                : (false, $"El endpoint respondió con error HTTP {codigo}.");
        }
        catch (TaskCanceledException)
        {
            return (false, "El endpoint no respondió en 5 segundos.");
        }
        catch (HttpRequestException ex)
        {
            return (false, $"No se pudo llegar al endpoint: {ex.Message}");
        }
    }

    private static string QueRevisar(SensorDto s) => s.Protocolo == "HTTP"
        ? "Revisa que el dispositivo esté encendido y enviando al servidor."
        : $"Revisa que el dispositivo esté encendido, conectado al broker MQTT y publicando en \"{(string.IsNullOrWhiteSpace(s.MqttTopic) ? "su tópico" : s.MqttTopic)}\".";

    private static string Hace(TimeSpan t) =>
        t.TotalMinutes < 1 ? "menos de un minuto"
        : t.TotalHours < 1 ? $"{(int)t.TotalMinutes} min"
        : t.TotalDays < 1 ? $"{(int)t.TotalHours} h {t.Minutes} min"
        : $"{(int)t.TotalDays} día(s)";

    private async Task EliminarAsync()
    {
        if (eliminando || btnEliminar == null) return;
        if (!confirmando)
        {
            confirmando = true;
            TextoBoton(btnEliminar, "Confirmar eliminación");
            return;
        }

        eliminando = true;
        btnEliminar.IsEnabled = false;
        var r = await ConexionesService.EliminarSensorAsync(sensor.Id);
        eliminando = false;
        btnEliminar.IsEnabled = true;
        if (r.Ok) Close(true);
        else
        {
            confirmando = false;
            TextoBoton(btnEliminar, "Eliminar sensor");
            MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo eliminar el sensor." : r.Mensaje);
        }
    }
}
