using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Mqtt;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.Conexiones;

public class ConexionesView : UserControl
{
    private static readonly string[] Medidas = { "temperatura", "humedad", "humedad_suelo", "uv", "luminosidad" };
    /// <summary>Lecturas en vivo que se conservan en memoria por sensor (por si el backend aún no las guardó).</summary>
    private static readonly TimeSpan VentanaVivo = TimeSpan.FromHours(3);
    /// <summary>Historial que se pide al backend: el rango más largo de la gráfica es 7 días.</summary>
    private static readonly TimeSpan Historial = TimeSpan.FromDays(7);
    private static readonly string[] DiasCortos = { "Dom", "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb" };

    private readonly StackPanel raiz = new();
    private readonly Border pestanasHost = new() { Margin = new Thickness(0, 0, 0, 16) };
    private readonly StackPanel contenido = new() { Spacing = 16 };
    private readonly TextBlock lblError = UiDron.T(string.Empty, 14, "#DC2626");
    private readonly DispatcherTimer reloj = new() { Interval = TimeSpan.FromSeconds(15) };
    private readonly bool puedeGestionar;

    private readonly Border contenedorGrafica = new();
    private readonly Border contenedorRango = new();
    private readonly Border contenedorLeyenda = new() { Margin = new Thickness(0, 8, 0, 0) };

    private readonly Border alertasTarjetas = new();
    private readonly Border alertasTabla = new();
    private readonly Control barraFiltros;
    private readonly ComboBox cmbTipoAlerta;
    private readonly ComboBox cmbNivel;
    private readonly CalendarDatePicker dpDesde;
    private readonly CalendarDatePicker dpHasta;
    private readonly TextBox txtBuscar;

    private List<SensorIot> sensores = new();
    private List<Lote> lotes = new();
    private List<SubLote> sublotes = new();
    private List<TipoSensor> tipos = new();
    private List<ConexionIot> conexiones = new();
    private List<AlertaSensor> alertas = new();
    private Dictionary<int, List<LecturaSensor>> lecturas = new();
    private Dictionary<int, string> nombresLotes = new();
    private Dictionary<int, string> nombresSublotes = new();
    private DateTime ultimasLecturas = DateTime.MinValue;

    private string pestana = "Panel";
    private int? sensorGrafica;
    private string rango = "24 h";
    private bool cargando = true;
    private bool visible = true;
    private (string Texto, bool Ok)? avisoProtocolos;
    private readonly HashSet<int> probando = new();

    private readonly PanelEnVivo enVivo = new();
    private readonly DispatcherTimer repintadoVivo = new() { Interval = TimeSpan.FromSeconds(5) };
    private readonly Dictionary<int, (double Valor, DateTime Fecha)> ultimoVivo = new();
    private readonly Dictionary<int, List<LecturaSensor>> lecturasVivo = new();
    private bool repintarPendiente;
    private ComboBox? comboGrafica;

    public ConexionesView()
    {
        Content = raiz;
        puedeGestionar = SesionActual.Usuario is { } usuario && (usuario.Puede(PermisosSensores.Gestionar) || usuario.EsAdministrador);

        var cabecera = UiDron.Cabecera("Conexiones", "Protocolos, sensores y alertas en tiempo real", null);
        cabecera.Margin = new Thickness(0, 0, 0, 20);
        raiz.Children.Add(cabecera);

        lblError.IsVisible = false;
        lblError.Margin = new Thickness(0, 0, 0, 12);
        raiz.Children.Add(lblError);
        raiz.Children.Add(pestanasHost);
        raiz.Children.Add(contenido);

        cmbTipoAlerta = VentanaModal.Opciones(new (string, object?)[]
        {
            ("Todos", null), ("Temperatura", "temperatura"), ("Humedad", "humedad"), ("Humedad del suelo", "humedad_suelo"), ("Radiación UV", "uv"), ("Luminosidad", "luminosidad"), ("pH", "ph"), ("Otros", "otro"),
        });
        cmbNivel = VentanaModal.Opciones(new (string, object?)[] { ("Todos", null), ("Muy alto", "Muy alto"), ("Muy bajo", "Muy bajo"), ("Nula", "Nula") });
        dpDesde = VentanaModal.Fecha();
        dpHasta = VentanaModal.Fecha();
        txtBuscar = VentanaModal.Texto("Buscar anomalía...");
        txtBuscar.InnerLeftContent = new Border { Padding = new Thickness(10, 0, 0, 0), Child = UiDron.I(Ico.Buscar, UiDron.Muted, 15) };
        cmbTipoAlerta.SelectionChanged += (_, _) => PintarTablaAnomalias();
        cmbNivel.SelectionChanged += (_, _) => PintarTablaAnomalias();
        dpDesde.SelectedDateChanged += (_, _) => PintarTablaAnomalias();
        dpHasta.SelectedDateChanged += (_, _) => PintarTablaAnomalias();
        txtBuscar.TextChanged += (_, _) => PintarTablaAnomalias();
        barraFiltros = CrearBarraFiltros();

        reloj.Tick += (_, _) => _ = RefrescarAsync();
        reloj.Start();

        var mqtt = MqttService.Instancia;
        mqtt.MensajeRecibido += AlRecibirMqtt;
        mqtt.EstadoCambiado += AlCambiarEstadoMqtt;
        repintadoVivo.Tick += (_, _) => RepintarVivo();
        repintadoVivo.Start();

        DetachedFromVisualTree += (_, _) =>
        {
            visible = false;
            reloj.Stop();
            repintadoVivo.Stop();
            mqtt.MensajeRecibido -= AlRecibirMqtt;
            mqtt.EstadoCambiado -= AlCambiarEstadoMqtt;
        };

        Pintar();
        _ = CargarAsync();
        _ = IniciarMqttAsync();
    }

    // ---------- MQTT en vivo ----------

    private async Task IniciarMqttAsync()
    {
        var mqtt = MqttService.Instancia;
        await mqtt.SuscribirAsync(ConexionEnVivo.Actual.TopicoSuscripcion);
        if (mqtt.EstaConectado)
        {
            enVivo.EstadoBroker("Conectado");
            return;
        }
        enVivo.EstadoBroker("Conectando...");
        var error = await mqtt.ConectarAsync();
        if (visible) enVivo.EstadoBroker(error == null ? "Conectado" : $"Error: {error}");
    }

    /// <summary>
    /// Tras guardar, eliminar o (des)activar una conexión: la tarjeta pasa a usar la conexión en vivo actual
    /// (mismo host, puerto, TLS, usuario y tópico de suscripción).
    /// </summary>
    private async Task AplicarConexionEnVivoAsync()
    {
        enVivo.Topico = ConexionEnVivo.Actual.TopicoSuscripcion;
        enVivo.EstadoBroker("Conectando...");
        var error = await MqttService.Instancia.AplicarConexionEnVivoAsync();
        if (visible) enVivo.EstadoBroker(error == null ? "Conectado" : $"Error: {error}");
        await SuscribirSensoresAsync();
    }

    /// <summary>Suscribe los tópicos de los sensores MQTT registrados en el backend.</summary>
    private async Task SuscribirSensoresAsync()
    {
        var conexionEnVivo = ConexionEnVivo.Actual;
        var vinculados = ConexionEnVivo.SensoresVinculados;
        RegistroLecturas.Instancia.ActualizarSensores(sensores);
        enVivo.SinSensoresRegistrados = !sensores.Any(s => ConexionEnVivo.RecibeDe(s, conexionEnVivo.TopicoSuscripcion, conexionEnVivo, vinculados));
        foreach (var topico in sensores.Where(EsMqtt).Select(s => s.MqttTopic!.Trim()).Distinct())
        {
            try { await MqttService.Instancia.SuscribirAsync(topico); }
            catch (Exception) { }
        }
    }

    private static bool EsMqtt(SensorDto s) =>
        !string.IsNullOrWhiteSpace(s.MqttTopic) && !(s.Protocolo ?? "MQTT").StartsWith("HTTP", StringComparison.OrdinalIgnoreCase);

    // Los eventos de MQTTnet llegan en un hilo de fondo: se pasan al hilo de la interfaz.
    private void AlRecibirMqtt(string topico, string payload)
    {
        var lectura = TelemetriaArduino.Interpretar(topico, payload);
        if (lectura != null) Dispatcher.UIThread.Post(() => AplicarLectura(lectura));
    }

    private void AlCambiarEstadoMqtt(string estado) => Dispatcher.UIThread.Post(() =>
    {
        if (visible) enVivo.EstadoBroker(estado);
    });

    private void AplicarLectura(LecturaTelemetria lectura)
    {
        if (!visible) return;
        var conexionEnVivo = ConexionEnVivo.Actual;
        var vinculados = ConexionEnVivo.SensoresVinculados;
        if (TelemetriaArduino.CoincideTopico(conexionEnVivo.TopicoSuscripcion, lectura.Topico)) enVivo.Aplicar(lectura);

        var fechaUtc = lectura.Fecha.ToUniversalTime().ToString("o", System.Globalization.CultureInfo.InvariantCulture);
        foreach (var s in sensores)
        {
            // Si el DHT22 falla no llegan temperatura ni humedad: esos sensores simplemente no se actualizan.
            // Vale el tópico propio del sensor o, si está vinculado a la conexión en vivo, el de suscripción.
            if (!ConexionEnVivo.RecibeDe(s, lectura.Topico, conexionEnVivo, vinculados)) continue;
            if (!lectura.Valores.TryGetValue(s.Medida, out var valor)) continue;

            ultimoVivo[s.Id] = (valor, lectura.Fecha);
            AplicarVivo(s);

            var nueva = new LecturaSensor
            {
                SensorId = s.Id,
                Valor = valor.ToString(System.Globalization.CultureInfo.InvariantCulture),
                FechaLectura = fechaUtc,
                Unidad = s.Unidad ?? string.Empty,
            };
            if (!lecturasVivo.TryGetValue(s.Id, out var buffer)) lecturasVivo[s.Id] = buffer = new List<LecturaSensor>();
            buffer.Add(nueva);
            var limite = DateTime.Now - VentanaVivo;
            buffer.RemoveAll(l => l.Fecha < limite);
            if (!lecturas.TryGetValue(s.Id, out var lista)) lecturas[s.Id] = lista = new List<LecturaSensor>();
            lista.Add(nueva);
            repintarPendiente = true;
        }
    }

    /// <summary>Superpone la última lectura MQTT sobre los datos del backend si es más reciente.</summary>
    private void AplicarVivo(SensorIot s)
    {
        if (!ultimoVivo.TryGetValue(s.Id, out var vivo)) return;
        // Pasado un minuto sin datos manda otra vez el estado del backend (p. ej. "desconectado").
        if (DateTime.Now - vivo.Fecha > TimeSpan.FromMinutes(1)) return;
        if (ConexionesService.FechaLocal(s.UltimaMedicion) is DateTime backend && backend >= vivo.Fecha) return;
        s.UltimoValor = vivo.Valor;
        s.UltimaMedicion = vivo.Fecha.ToUniversalTime().ToString("o", System.Globalization.CultureInfo.InvariantCulture);
        s.EstadoConexion = "conectado";
    }

    private void AplicarVivoATodos()
    {
        foreach (var s in sensores) AplicarVivo(s);
    }

    /// <summary>Repinta el panel como mucho cada 5 s con los datos en vivo, sin cerrar un desplegable abierto.</summary>
    private void RepintarVivo()
    {
        if (!repintarPendiente || !visible || cargando || pestana != "Panel") return;
        if (comboGrafica?.IsDropDownOpen == true) return;
        repintarPendiente = false;
        Pintar();
    }

    private async Task CargarAsync()
    {
        var tSensores = ConexionesService.SensoresAsync();
        var tTerritorio = TerritorioService.CargarTodoAsync();
        var tTipos = ConexionesService.TiposAsync();
        var tConexiones = ConexionesService.ConexionesAsync();
        var tAlertas = ConexionesService.TodasAlertasAsync();

        var rSensores = await tSensores;
        var (l, s, errorTerritorio) = await tTerritorio;
        var rTipos = await tTipos;
        var rConexiones = await tConexiones;
        var rAlertas = await tAlertas;

        sensores = rSensores.Dato ?? new List<SensorIot>();
        lotes = l;
        sublotes = s;
        nombresLotes = lotes.GroupBy(x => x.Id).ToDictionary(g => g.Key, g => g.First().Nombre);
        nombresSublotes = sublotes.GroupBy(x => x.Id).ToDictionary(g => g.Key, g => g.First().Nombre);
        tipos = rTipos.Dato ?? new List<TipoSensor>();
        conexiones = rConexiones.Dato ?? new List<ConexionIot>();
        alertas = rAlertas.Dato ?? new List<AlertaSensor>();
        AplicarVivoATodos();
        _ = SuscribirSensoresAsync();

        var falla = !rSensores.Ok ? rSensores.Mensaje : !rAlertas.Ok ? rAlertas.Mensaje : !rConexiones.Ok ? rConexiones.Mensaje : errorTerritorio;
        MostrarError(falla == null ? null : string.IsNullOrWhiteSpace(falla) ? "No se pudieron cargar los datos de conexiones." : falla);

        await CargarLecturasAsync();
        cargando = false;
        if (visible) Pintar();
    }

    private async Task CargarLecturasAsync()
    {
        var desde = DateTime.Now - Historial;
        var tareas = sensores.Select(async s => (s.Id, R: await ConexionesService.LecturasAsync(s.Id, desde))).ToList();
        var resultados = await Task.WhenAll(tareas);
        lecturas = resultados.Where(r => r.R.Ok).ToDictionary(r => r.Id, r => r.R.Dato ?? new List<LecturaSensor>());
        // Conserva las lecturas MQTT que el backend todavía no devuelve.
        foreach (var (id, vivas) in lecturasVivo)
        {
            if (!lecturas.TryGetValue(id, out var lista)) lecturas[id] = lista = new List<LecturaSensor>();
            var ultima = lista.Select(l => l.Fecha).Where(f => f != null).DefaultIfEmpty(null).Max();
            lista.AddRange(vivas.Where(l => ultima == null || l.Fecha > ultima));
        }
        ultimasLecturas = DateTime.Now;
    }

    private async Task RefrescarAsync()
    {
        if (cargando) return;
        var tSensores = ConexionesService.SensoresAsync();
        var tAlertas = ConexionesService.TodasAlertasAsync();
        var tConexiones = ConexionesService.ConexionesAsync();
        var rSensores = await tSensores;
        var rAlertas = await tAlertas;
        var rConexiones = await tConexiones;
        if (!visible) return;
        if (rSensores.Ok)
        {
            sensores = rSensores.Dato ?? new List<SensorIot>();
            AplicarVivoATodos();
            _ = SuscribirSensoresAsync();
        }
        if (rAlertas.Ok) alertas = rAlertas.Dato ?? new List<AlertaSensor>();
        if (rConexiones.Ok) conexiones = rConexiones.Dato ?? new List<ConexionIot>();
        if ((DateTime.Now - ultimasLecturas).TotalSeconds >= 55) await CargarLecturasAsync();
        if (rSensores.Ok) MostrarError(null);
        if (visible) Pintar();
    }

    private async Task RecargarConexionesAsync()
    {
        var r = await ConexionesService.ConexionesAsync();
        if (r.Ok) conexiones = r.Dato ?? new List<ConexionIot>();
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron cargar las conexiones." : r.Mensaje);
        Pintar();
    }

    private void MostrarError(string? mensaje)
    {
        lblError.Text = mensaje ?? string.Empty;
        lblError.IsVisible = !string.IsNullOrWhiteSpace(mensaje);
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private SensorIot? Sensor(int id) => sensores.FirstOrDefault(s => s.Id == id);

    private string Ubicacion(SensorDto? s) => UiConexion.Ubicacion(s, nombresLotes, nombresSublotes);

    private List<Anomalia> Anomalias() => alertas
        .Select(a =>
        {
            var s = Sensor(a.SensorId);
            return new Anomalia
            {
                Alerta = a,
                Sensor = s,
                Ubicacion = Ubicacion(s),
                Fecha = a.Fecha ?? DateTime.MinValue,
                // Resuelta si el backend la cerró (volvió al rango) o si se marcó a mano en esta app.
                Resuelta = a.CerradaEnBackend || ConexionesLocal.Resuelta(a.Id),
            };
        })
        .OrderByDescending(a => a.Fecha)
        .ToList();

    private void Pintar()
    {
        var anomalias = Anomalias();
        PintarPestanas(anomalias.Count(a => !a.Resuelta));

        if (pestana == "Alertas")
        {
            if (!contenido.Children.Contains(barraFiltros))
            {
                contenido.Children.Clear();
                contenido.Children.Add(alertasTarjetas);
                contenido.Children.Add(barraFiltros);
                contenido.Children.Add(alertasTabla);
            }
            PintarAlertas(anomalias);
            return;
        }

        contenido.Children.Clear();
        if (pestana == "Panel")
        {
            UiConexion.Quitar(enVivo);
            contenido.Children.Add(enVivo);
        }
        if (cargando)
        {
            contenido.Children.Add(UiDron.Rejilla(4, 16, Enumerable.Range(0, 4).Select(_ => (Control)UiDron.Esqueleto(86))));
            contenido.Children.Add(UiDron.Esqueleto(360));
            return;
        }
        if (pestana == "Protocolos") PintarProtocolos();
        else PintarPanel();
    }

    private void PintarPestanas(int activas)
    {
        var titulos = new[] { "Panel", "Protocolos", "Alertas" };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,4,*,4,*") };
        for (var i = 0; i < titulos.Length; i++)
        {
            var titulo = titulos[i];
            var activa = titulo == pestana;
            var texto = UiDron.T(titulo, 14, activa ? UiDron.Primario : "#992D7A3E", FontWeight.SemiBold, false);
            var fila = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Center };
            fila.Children.Add(texto);
            if (titulo == "Alertas" && activas > 0)
            {
                var badge = UiDron.T(activas > 99 ? "99+" : activas.ToString(), 11, "#FFFFFF", FontWeight.Bold, false);
                badge.HorizontalAlignment = HorizontalAlignment.Center;
                fila.Children.Add(new Border
                {
                    Background = UiDron.C("#DC2626"),
                    CornerRadius = new CornerRadius(9),
                    MinWidth = 18,
                    Height = 18,
                    Padding = new Thickness(5, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = badge,
                });
            }
            var boton = new Border
            {
                Padding = new Thickness(0, 9),
                CornerRadius = new CornerRadius(8),
                Background = activa ? Brushes.White : Brushes.Transparent,
                BoxShadow = activa ? BoxShadows.Parse("0 1 2 0 #14000000") : default,
                Child = fila,
            };
            if (!activa)
            {
                boton.PointerEntered += (_, _) => texto.Foreground = UiDron.C(UiDron.Primario);
                boton.PointerExited += (_, _) => texto.Foreground = UiDron.C("#992D7A3E");
            }
            Grid.SetColumn(boton, i * 2);
            grid.Children.Add(UiCultivo.Clic(boton, () =>
            {
                if (pestana == titulo) return;
                pestana = titulo;
                Pintar();
            }));
        }
        pestanasHost.Child = new Border
        {
            Background = UiDron.C("#E3EDE1"),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(4),
            Child = grid,
        };
    }

    private static double? Promedio(IEnumerable<SensorIot> grupo)
    {
        var valores = grupo.Where(s => s.EnLinea && s.UltimoValor.HasValue).Select(s => s.UltimoValor!.Value).ToList();
        return valores.Count == 0 ? null : valores.Average();
    }

    private string Actual(string medida)
    {
        var grupo = sensores.Where(s => s.Medida == medida).ToList();
        var valor = Promedio(grupo);
        if (valor == null) return "—";
        var referencia = grupo.First();
        return UiConexion.ConUnidad(valor.Value, medida == "luminosidad" ? 0 : referencia.Decimales ?? 1, referencia.Unidad);
    }

    private void PintarPanel()
    {
        var enLinea = sensores.Count(s => s.EnLinea);
        var desconectados = sensores.Count - enLinea;
        var punto = new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(4), Background = UiDron.C(desconectados > 0 ? "#9CA3AF" : "#10B981"), VerticalAlignment = VerticalAlignment.Center };
        var extra = UiDron.Fila(5, punto, UiDron.T($"{desconectados} desconectado{(desconectados == 1 ? string.Empty : "s")}", 12, UiDron.Muted, envolver: false));

        contenido.Children.Add(UiDron.Rejilla(4, 16, new[]
        {
            UiConexion.Indicador(IcoConexion.Wifi, "#E8F5EA", UiDron.Primario, "Sensores conectados", $"{enLinea} / {sensores.Count}", extra),
            UiConexion.Indicador(IcoConexion.Termometro, "#FFF1E6", "#EA580C", "Temperatura actual", Actual("temperatura")),
            UiConexion.Indicador(Ico.Gotas, "#EFF6FF", "#2563EB", "Humedad actual", Actual("humedad")),
            sensores.Any(s => s.Medida == "luminosidad") || !sensores.Any(s => s.Medida == "uv")
                ? UiConexion.Indicador(IcoConexion.Sol, "#FEF9C3", "#CA8A04", "Luminosidad actual", Actual("luminosidad"))
                : UiConexion.Indicador(IcoConexion.Sol, "#FEF9C3", "#CA8A04", "Índice UV actual", Actual("uv")),
        }));

        var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,16,*") };
        fila.Children.Add(TarjetaGrafica());
        var dona = TarjetaDona();
        Grid.SetColumn(dona, 2);
        fila.Children.Add(dona);
        contenido.Children.Add(fila);

        contenido.Children.Add(TarjetaSensores());
    }

    private Control TarjetaGrafica()
    {
        var titulo = new StackPanel { Spacing = 2 };
        titulo.Children.Add(UiDron.T("Lecturas de sensores", 17, UiDron.Texto, FontWeight.Bold));
        var vivo = new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = UiDron.C("#10B981"), VerticalAlignment = VerticalAlignment.Center };
        titulo.Children.Add(UiDron.Fila(6, vivo, UiDron.T("En vivo", 12, UiDron.Muted, envolver: false)));

        var opciones = new List<(string, object?)> { ("Todos los sensores", null) };
        foreach (var medida in Medidas)
        {
            var primero = sensores.Where(s => s.Medida == medida).OrderBy(s => s.Nombre, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
            if (primero != null) opciones.Add((primero.Nombre, primero.Id));
        }
        if (sensorGrafica is int elegido && opciones.All(o => !Equals(o.Item2, elegido))) sensorGrafica = null;
        var combo = VentanaModal.Opciones(opciones, sensorGrafica);
        comboGrafica = combo;
        combo.MinWidth = 170;
        combo.SelectionChanged += (_, _) =>
        {
            sensorGrafica = VentanaModal.Valor(combo) as int?;
            PintarGrafica();
        };

        var controles = UiDron.Fila(8, combo, contenedorRango);
        controles.VerticalAlignment = VerticalAlignment.Top;
        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 12) };
        cabecera.Children.Add(titulo);
        Grid.SetColumn(controles, 1);
        cabecera.Children.Add(controles);

        UiConexion.Quitar(contenedorRango);
        UiConexion.Quitar(contenedorGrafica);
        UiConexion.Quitar(contenedorLeyenda);
        var panel = new StackPanel();
        panel.Children.Add(cabecera);
        panel.Children.Add(contenedorGrafica);
        panel.Children.Add(contenedorLeyenda);
        PintarGrafica();
        return UiDron.Card(panel, new Thickness(20));
    }

    private void PintarRango()
    {
        var fila = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
        foreach (var r in new[] { "1 h", "24 h", "7 días" })
        {
            var activo = r == rango;
            var opcion = new Border
            {
                Padding = new Thickness(10, 5),
                CornerRadius = new CornerRadius(6),
                Background = activo ? Brushes.White : Brushes.Transparent,
                BoxShadow = activo ? BoxShadows.Parse("0 1 2 0 #14000000") : default,
                Child = UiDron.T(r, 12, activo ? UiDron.Primario : UiDron.Muted, FontWeight.SemiBold, false),
            };
            fila.Children.Add(UiCultivo.Clic(opcion, () =>
            {
                rango = r;
                PintarGrafica();
            }));
        }
        contenedorRango.Background = UiDron.C(UiDron.MutedFondo);
        contenedorRango.CornerRadius = new CornerRadius(8);
        contenedorRango.Padding = new Thickness(3);
        contenedorRango.VerticalAlignment = VerticalAlignment.Center;
        contenedorRango.Child = fila;
    }

    private void PintarGrafica()
    {
        PintarRango();
        var (etiquetas, series, minimo, maximo, derecha) = DatosGrafica();
        if (series.Count == 0 || series.All(s => s.Valores.All(v => v == null)))
        {
            var vacio = UiCultivo.Vacio(Ico.Barras, "Sin lecturas en este rango", "Cuando los sensores envíen datos verás aquí su comportamiento.");
            contenedorGrafica.Child = new Border { Height = 300, Child = vacio };
        }
        else
        {
            contenedorGrafica.Child = new GraficaSensores(etiquetas, series, 300, minimo, maximo, derecha);
        }
        contenedorLeyenda.Child = UiConexion.Leyenda(series.Select(s => (s.Nombre, s.Color)));
    }

    private (string[] Etiquetas, List<SerieSensor> Series, double? Minimo, double? Maximo, bool Derecha) DatosGrafica()
    {
        var ahora = DateTime.Now;
        int n;
        TimeSpan paso;
        DateTime inicio;
        Func<DateTime, string> etiqueta;
        switch (rango)
        {
            case "1 h":
                n = 12;
                paso = TimeSpan.FromMinutes(5);
                var bloque = new DateTime(ahora.Year, ahora.Month, ahora.Day, ahora.Hour, ahora.Minute / 5 * 5, 0);
                inicio = bloque.AddMinutes(-5 * (n - 1));
                etiqueta = d => d.ToString("HH:mm");
                break;
            case "7 días":
                n = 7;
                paso = TimeSpan.FromDays(1);
                inicio = ahora.Date.AddDays(-(n - 1));
                etiqueta = d => d.Date == ahora.Date ? "Hoy" : DiasCortos[(int)d.DayOfWeek];
                break;
            default:
                n = 24;
                paso = TimeSpan.FromHours(1);
                inicio = new DateTime(ahora.Year, ahora.Month, ahora.Day, ahora.Hour, 0, 0).AddHours(-(n - 1));
                etiqueta = d => d.ToString("HH:00");
                break;
        }

        var etiquetas = Enumerable.Range(0, n).Select(i => etiqueta(inicio + paso * i)).ToArray();

        double?[] Serie(IEnumerable<SensorIot> grupo)
        {
            var sumas = new double[n];
            var cuentas = new int[n];
            foreach (var s in grupo)
            {
                if (!lecturas.TryGetValue(s.Id, out var lista)) continue;
                foreach (var l in lista)
                {
                    if (l.Fecha is not DateTime f || l.Numero is not double v) continue;
                    var indice = (int)Math.Floor((f - inicio) / paso);
                    if (indice < 0 || indice >= n) continue;
                    sumas[indice] += v;
                    cuentas[indice]++;
                }
            }
            return Enumerable.Range(0, n).Select(i => cuentas[i] == 0 ? (double?)null : sumas[i] / cuentas[i]).ToArray();
        }

        var series = new List<SerieSensor>();
        if (sensorGrafica is int id && Sensor(id) is SensorIot sensor)
        {
            var luz = sensor.Medida is "luminosidad" or "uv";
            series.Add(new SerieSensor(UiConexion.NombreMedida(sensor.Medida, sensor), UiConexion.ColorSerie(sensor.Medida),
                Serie(new[] { sensor }), luz, UiConexion.Unidad(sensor.Unidad)));
            return (etiquetas, series, sensor.ValorMinimoSensor, sensor.ValorMaximoSensor, luz);
        }

        foreach (var medida in Medidas)
        {
            var grupo = sensores.Where(s => s.Medida == medida).ToList();
            if (grupo.Count == 0) continue;
            series.Add(new SerieSensor(UiConexion.NombreMedida(medida), UiConexion.ColorSerie(medida), Serie(grupo),
                medida == "luminosidad", UiConexion.Unidad(grupo[0].Unidad)));
        }
        return (etiquetas, series, null, null, false);
    }

    private Control TarjetaDona()
    {
        var alerta = sensores.Count(s => s.Alerta);
        var desconectados = sensores.Count(s => !s.EnLinea);
        var conectados = sensores.Count - alerta - desconectados;

        var panel = new StackPanel { Spacing = 2 };
        panel.Children.Add(UiDron.T("Estado de sensores", 17, UiDron.Texto, FontWeight.Bold));
        panel.Children.Add(UiDron.T("Distribución actual", 12, UiDron.Muted));
        var dona = new DonaSensores(conectados, desconectados, alerta, 190)
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 28, 0, 24),
        };
        panel.Children.Add(dona);
        panel.Children.Add(UiConexion.Leyenda(new[]
        {
            ($"Conectados ({conectados})", "#2E9E4F"),
            ($"Desconectados ({desconectados})", "#6B7280"),
            ($"Con alerta ({alerta})", "#C8102E"),
        }, 12));
        return UiDron.Card(panel, new Thickness(20));
    }

    private Control TarjetaSensores()
    {
        var acciones = new List<Control>();
        if (puedeGestionar)
        {
            acciones.Add(UiDron.Btn("Tipo de sensor", "ghost", Ico.Mas, true, () => _ = NuevoTipoAsync()));
            acciones.Add(UiDron.Btn("Nuevo sensor", "primary", Ico.Mas, true, () => _ = NuevoSensorAsync()));
        }

        Control cuerpo;
        if (sensores.Count == 0)
        {
            cuerpo = UiCultivo.Vacio(Ico.Satelite, "Aún no hay sensores", "Registra un tipo de sensor y luego tu primer sensor MQTT o HTTP.", null, true);
        }
        else
        {
            var filas = sensores
                .OrderBy(s => Array.IndexOf(Medidas, s.Medida) is var i && i >= 0 ? i : 9)
                .ThenBy(s => s.Nombre, StringComparer.OrdinalIgnoreCase)
                .Select(s =>
                {
                    var (estado, color) = s.Alerta ? ("Con alerta", "#DC2626") : s.EnLinea ? ("Conectado", "#10B981") : ("Desconectado", "#9CA3AF");
                    var punto = new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = UiDron.C(color), VerticalAlignment = VerticalAlignment.Center };
                    var valor = s.EnLinea && s.UltimoValor is double v ? UiConexion.ConUnidad(v, s.Decimales ?? 1, s.Unidad) : "—";
                    var codigo = UiConexion.Codigo(s.Nombre);
                    return new Control[]
                    {
                        UiCultivo.Clic(codigo, () => _ = AbrirSensorAsync(s)),
                        UiConexion.BadgeTipo(s.Medida, s),
                        UiDron.T(Ubicacion(s), 13, UiDron.Texto, null, false),
                        UiConexion.BadgeProtocolo(s.Protocolo),
                        UiDron.T(UiConexion.Hace(s.UltimaMedicion), 13, UiDron.Muted, null, false),
                        UiDron.T(valor, 13, s.Alerta ? "#B91C1C" : UiDron.Texto, FontWeight.Bold, false),
                        UiDron.Fila(6, punto, UiDron.T(estado, 13, UiDron.Texto, null, false)),
                    };
                })
                .ToList();
            cuerpo = Tabla(new[] { "ID", "Tipo", "Ubicación / lote", "Protocolo", "Última lectura", "Valor actual", "Estado" },
                "1*,1.3*,1.4*,1*,1.2*,1.2*,1.3*", filas);
        }
        return UiConexion.Tarjeta("Sensores", null, cuerpo, acciones.ToArray());
    }

    private static Control Tabla(string[] columnas, string anchos, List<Control[]> filas)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(anchos) };
        var fila = 0;
        void Agregar(Control[] celdas, bool cabecera, bool ultima)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var fondo = new Border
            {
                Background = UiDron.C(cabecera ? "#F2F6F1" : "#FFFFFF"),
                BorderBrush = UiDron.C("#EEF2ED"),
                BorderThickness = new Thickness(0, 0, 0, ultima ? 0 : 1),
            };
            Grid.SetRow(fondo, fila);
            Grid.SetColumnSpan(fondo, columnas.Length);
            grid.Children.Add(fondo);
            for (var c = 0; c < celdas.Length && c < columnas.Length; c++)
            {
                var celda = new Border { Padding = new Thickness(14, cabecera ? 10 : 12), Child = celdas[c], VerticalAlignment = VerticalAlignment.Center };
                Grid.SetRow(celda, fila);
                Grid.SetColumn(celda, c);
                grid.Children.Add(celda);
            }
            fila++;
        }
        Agregar(columnas.Select(c => (Control)UiDron.T(c, 12, UiDron.Muted, FontWeight.SemiBold, false)).ToArray(), true, filas.Count == 0);
        for (var i = 0; i < filas.Count; i++) Agregar(filas[i], false, i == filas.Count - 1);
        return new ScrollViewer
        {
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = new Border { MinWidth = 860, CornerRadius = new CornerRadius(8), ClipToBounds = true, Child = grid },
        };
    }

    private async Task AbrirSensorAsync(SensorDto sensor)
    {
        if (Ventana() is not Window ventana) return;
        var cambio = await new SensorDetalleWindow(sensor, puedeGestionar).ShowDialog<bool>(ventana);
        if (cambio) await CargarAsync();
    }

    private async Task NuevoSensorAsync()
    {
        if (Ventana() is not Window ventana) return;
        var guardado = await new SensorFormWindow(tipos, lotes, sublotes).ShowDialog<bool>(ventana);
        if (guardado) await CargarAsync();
    }

    private async Task NuevoTipoAsync()
    {
        if (Ventana() is not Window ventana) return;
        var guardado = await new TipoSensorWindow().ShowDialog<bool>(ventana);
        if (guardado) await CargarAsync();
    }

    private double PorMinuto(bool http)
    {
        var desde = DateTime.Now.AddMinutes(-60);
        var ids = sensores.Where(s => (s.Protocolo ?? "MQTT").StartsWith("HTTP", StringComparison.OrdinalIgnoreCase) == http).Select(s => s.Id);
        var total = ids.Sum(id => lecturas.TryGetValue(id, out var l) ? l.Count(x => x.Fecha >= desde) : 0);
        return total / 60.0;
    }

    private static string Tasa(double valor) => valor >= 10 || valor == 0 ? Math.Round(valor).ToString("0") : valor.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);

    private void PintarProtocolos()
    {
        var mqtt = sensores.Where(s => !(s.Protocolo ?? "MQTT").StartsWith("HTTP", StringComparison.OrdinalIgnoreCase)).ToList();
        var http = sensores.Where(s => (s.Protocolo ?? string.Empty).StartsWith("HTTP", StringComparison.OrdinalIgnoreCase)).ToList();
        var mqttActivo = mqtt.Any(s => s.EnLinea);
        var httpActivo = http.Any(s => s.EnLinea);

        var tarjetas = new Grid { ColumnDefinitions = new ColumnDefinitions("*,16,*") };
        tarjetas.Children.Add(TarjetaProtocolo(IcoConexion.Radio, "MQTT",
            $"{(mqttActivo ? "Conectado" : "Sin conexión")} · {Tasa(PorMinuto(false))} mensajes/min · {mqtt.Count(s => s.EnLinea)}/{mqtt.Count} sensores",
            mqttActivo ? UiDron.Badge("Conectado", "#DCFCE7", "#15803D") : UiDron.Badge("Sin conexión", "#F3F4F6", "#6B7280")));
        var tarjetaHttp = TarjetaProtocolo(IcoConexion.Red, "HTTP",
            $"{(httpActivo ? "Activo" : "Inactivo")} · {Tasa(PorMinuto(true))} peticiones/min · {http.Count(s => s.EnLinea)}/{http.Count} sensores",
            httpActivo ? UiDron.Badge("Activo", "#DBEAFE", "#1D4ED8") : UiDron.Badge("Inactivo", "#F3F4F6", "#6B7280"));
        Grid.SetColumn(tarjetaHttp, 2);
        tarjetas.Children.Add(tarjetaHttp);
        contenido.Children.Add(tarjetas);

        if (avisoProtocolos is { } aviso)
        {
            var cerrar = UiDron.Btn(string.Empty, "ghost", Ico.X, true, () =>
            {
                avisoProtocolos = null;
                Pintar();
            });
            cerrar.Padding = new Thickness(4);
            contenido.Children.Add(UiDron.Aviso(aviso.Texto, aviso.Ok ? "exito" : "error", cerrar, aviso.Ok ? Ico.CheckCirculo : Ico.XCirculo));
        }

        Control cuerpo;
        if (conexiones.Count == 0)
        {
            cuerpo = UiCultivo.Vacio(IcoConexion.Ruta, "Sin conexiones configuradas",
                puedeGestionar ? "Agrega un broker MQTT o un endpoint HTTP para vincular tus sensores." : "Aún no se han configurado brokers ni endpoints.", null, true);
        }
        else
        {
            var lista = new StackPanel();
            for (var i = 0; i < conexiones.Count; i++)
            {
                var fila = FilaConexion(conexiones[i]);
                if (i > 0) fila.BorderThickness = new Thickness(0, 1, 0, 0);
                lista.Children.Add(fila);
            }
            cuerpo = lista;
        }

        var acciones = puedeGestionar
            ? new Control[] { UiDron.Btn("Nueva conexión", "primary", Ico.Mas, clic: () => _ = EditarConexionAsync(null)) }
            : Array.Empty<Control>();
        contenido.Children.Add(UiConexion.Tarjeta("Conexiones configuradas", "Brokers y servicios vinculados a tus sensores", cuerpo, acciones));
    }

    private static Control TarjetaProtocolo(string icono, string titulo, string detalle, Control estado)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        grid.Children.Add(new Border
        {
            Background = UiDron.C("#EEF4EC"),
            CornerRadius = new CornerRadius(10),
            Width = 44,
            Height = 44,
            Margin = new Thickness(0, 0, 14, 0),
            Child = UiDron.I(icono, UiDron.Primario, 20),
        });
        var textos = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2 };
        textos.Children.Add(UiDron.T(titulo, 16, UiDron.Texto, FontWeight.Bold));
        textos.Children.Add(UiDron.T(detalle, 12, UiDron.Muted));
        Grid.SetColumn(textos, 1);
        grid.Children.Add(textos);
        estado.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(estado, 2);
        grid.Children.Add(estado);
        return UiDron.Card(grid, new Thickness(16));
    }

    private Border FilaConexion(ConexionIot c)
    {
        var extras = ConexionesLocal.Extras(c.Id);
        var activa = extras.Activo ?? c.Activo;
        var vinculados = extras.Sensores?.Count(id => sensores.Any(s => s.Id == id)) ?? sensores.Count(s => s.GlobalConfigId == c.Id);
        var destino = c.EsHttp ? c.Agente : $"{c.Agente}:{c.Puerto}";

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto,Auto") };
        grid.Children.Add(new Border
        {
            Background = UiDron.C("#EEF4EC"),
            CornerRadius = new CornerRadius(8),
            Width = 36,
            Height = 36,
            Margin = new Thickness(0, 0, 14, 0),
            Child = UiDron.I(IcoConexion.Ruta, UiDron.Primario, 18),
        });
        var textos = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2 };
        textos.Children.Add(UiDron.T(c.Nombre, 14, UiDron.Texto, FontWeight.Bold, false));
        textos.Children.Add(UiDron.T($"{(c.EsHttp ? "HTTP" : "MQTT")} · {destino}", 12, UiDron.Muted, null, false));
        Grid.SetColumn(textos, 1);
        grid.Children.Add(textos);

        var cuenta = UiDron.T($"{vinculados} sensor{(vinculados == 1 ? string.Empty : "es")} vinculado{(vinculados == 1 ? string.Empty : "s")}", 12, UiDron.Muted, null, false);
        cuenta.Margin = new Thickness(12, 0);
        Grid.SetColumn(cuenta, 2);
        grid.Children.Add(cuenta);

        var estado = activa ? UiDron.Badge("Activa", "#DCFCE7", "#15803D") : UiDron.Badge("Desactivada", "#F3F4F6", "#6B7280");
        estado.Margin = new Thickness(0, 0, 12, 0);
        Grid.SetColumn(estado, 3);
        grid.Children.Add(estado);

        var botones = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        if (puedeGestionar) botones.Children.Add(UiDron.Btn("Editar", "ghost", Ico.Lapiz, true, () => _ = EditarConexionAsync(c)));
        var probar = UiDron.Btn(probando.Contains(c.Id) ? "Probando..." : "Probar", "ghost", IcoConexion.PlayCirculo, true, () => _ = ProbarConexionAsync(c));
        probar.IsEnabled = !probando.Contains(c.Id);
        botones.Children.Add(probar);
        if (puedeGestionar)
        {
            botones.Children.Add(UiDron.Btn(activa ? "Desactivar" : "Activar", "ghost", Ico.Encender, true, () =>
            {
                extras.Activo = !activa;
                ConexionesLocal.GuardarExtras(c.Id, extras);
                avisoProtocolos = ($"{c.Nombre} quedó {(activa ? "desactivada" : "activada")}.", true);
                Pintar();
                if (!c.EsHttp) _ = AplicarConexionEnVivoAsync();
            }));
            var eliminar = UiDron.Btn(string.Empty, "rojo", Ico.Basura, true, () => _ = EliminarConexionAsync(c));
            eliminar.Padding = new Thickness(8, 6);
            botones.Children.Add(eliminar);
        }
        Grid.SetColumn(botones, 4);
        grid.Children.Add(botones);

        return new Border
        {
            Padding = new Thickness(0, 14),
            BorderBrush = UiDron.C("#EEF2ED"),
            Child = grid,
        };
    }

    private async Task ProbarConexionAsync(ConexionIot c)
    {
        if (!probando.Add(c.Id)) return;
        Pintar();
        var r = await ConexionesService.ProbarAsync(c);
        probando.Remove(c.Id);
        avisoProtocolos = ($"{c.Nombre}: {r.Mensaje}", r.Ok);
        if (visible) Pintar();
    }

    private async Task EditarConexionAsync(ConexionIot? c)
    {
        if (Ventana() is not Window ventana) return;
        var guardado = await new ConexionFormWindow(c, sensores).ShowDialog<bool>(ventana);
        if (!guardado) return;
        avisoProtocolos = (c == null ? "Conexión creada correctamente." : "Conexión actualizada correctamente.", true);
        await RecargarConexionesAsync();
        await AplicarConexionEnVivoAsync();
    }

    private async Task EliminarConexionAsync(ConexionIot c)
    {
        if (Ventana() is not Window ventana) return;
        var eliminada = await new ConfirmarWindow("Eliminar conexión",
            $"¿Seguro que quieres eliminar «{c.Nombre}»? Los sensores vinculados no se eliminan.", "Eliminar",
            async () =>
            {
                var r = await ConexionesService.EliminarConexionAsync(c.Id);
                return r.Ok ? null : string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo eliminar la conexión." : r.Mensaje;
            }).ShowDialog<bool>(ventana);
        if (!eliminada) return;
        ConexionEnVivo.Olvidar(c.Id);
        ConexionesLocal.QuitarExtras(c.Id);
        avisoProtocolos = ($"Se eliminó «{c.Nombre}».", true);
        await RecargarConexionesAsync();
        await AplicarConexionEnVivoAsync();
    }

    private Control CrearBarraFiltros()
    {
        var exportar = UiDron.Btn("Exportar registro", "ghost", IcoConexion.Descargar);
        var menu = new MenuFlyout();
        var csv = new MenuItem { Header = "Exportar CSV" };
        csv.Click += (_, _) => _ = ExportarAsync(false);
        var pdf = new MenuItem { Header = "Exportar PDF" };
        pdf.Click += (_, _) => _ = ExportarAsync(true);
        menu.Items.Add(csv);
        menu.Items.Add(pdf);
        exportar.Flyout = menu;
        exportar.VerticalAlignment = VerticalAlignment.Bottom;
        txtBuscar.VerticalAlignment = VerticalAlignment.Bottom;

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,12,*,12,*,12,*,12,1.3*,12,Auto") };
        var campos = new Control[]
        {
            VentanaModal.Campo("Tipo de sensor", cmbTipoAlerta),
            VentanaModal.Campo("Nivel", cmbNivel),
            VentanaModal.Campo("Desde", dpDesde),
            VentanaModal.Campo("Hasta", dpHasta),
            txtBuscar,
            exportar,
        };
        for (var i = 0; i < campos.Length; i++)
        {
            Grid.SetColumn(campos[i], i * 2);
            grid.Children.Add(campos[i]);
        }
        return UiDron.Card(grid, new Thickness(16));
    }

    private void PintarAlertas(List<Anomalia> anomalias)
    {
        var hoy = DateTime.Today;
        alertasTarjetas.Child = UiDron.Rejilla(4, 16, new[]
        {
            UiConexion.Indicador(IcoConexion.FlechaArriba, "#FEE2E2", "#DC2626", "Muy alto", anomalias.Count(a => a.Nivel == "Muy alto").ToString()),
            UiConexion.Indicador(IcoConexion.FlechaAbajo, "#DBEAFE", "#2563EB", "Muy bajo", anomalias.Count(a => a.Nivel == "Muy bajo").ToString()),
            UiConexion.Indicador(IcoConexion.Menos, "#F3F4F6", "#6B7280", "Nula / sin lectura", (anomalias.Count(a => a.Nivel == "Nula") + sensores.Count(s => !s.EnLinea)).ToString()),
            UiConexion.Indicador(Ico.Alerta, "#E8F5EA", UiDron.Primario, "Total hoy", anomalias.Count(a => a.Fecha.Date == hoy).ToString()),
        });
        PintarTablaAnomalias(anomalias);
    }

    private List<Anomalia> Filtrar(List<Anomalia> anomalias)
    {
        var tipo = VentanaModal.Valor(cmbTipoAlerta) as string;
        var nivel = VentanaModal.Valor(cmbNivel) as string;
        var desde = dpDesde.SelectedDate?.Date;
        var hasta = dpHasta.SelectedDate?.Date;
        var texto = txtBuscar.Text?.Trim() ?? string.Empty;

        return anomalias.Where(a =>
            (tipo == null || (tipo == "otro" ? !Medidas.Contains(a.Medida) && a.Medida != "ph" : a.Medida == tipo)) &&
            (nivel == null || a.Nivel == nivel) &&
            (desde == null || a.Fecha.Date >= desde) &&
            (hasta == null || a.Fecha.Date <= hasta) &&
            (texto.Length == 0 ||
                a.Titulo.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                a.SensorNombre.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                a.Ubicacion.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                a.Estado.Contains(texto, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    private void PintarTablaAnomalias() => PintarTablaAnomalias(Anomalias());

    private void PintarTablaAnomalias(List<Anomalia> todas)
    {
        if (pestana != "Alertas") return;
        Control cuerpo;
        if (cargando)
        {
            cuerpo = UiDron.T("Cargando anomalías...", 14, UiDron.Muted);
        }
        else
        {
            var lista = Filtrar(todas);
            if (lista.Count == 0)
            {
                cuerpo = UiCultivo.Vacio(Ico.CheckCirculo, todas.Count == 0 ? "Sin anomalías registradas" : "Sin resultados",
                    todas.Count == 0 ? "Los sensores no han reportado valores fuera de rango." : "Ninguna anomalía coincide con los filtros.", null, true);
            }
            else
            {
                var filas = lista.Select(a =>
                {
                    var sensor = new StackPanel { Spacing = 1 };
                    sensor.Children.Add(UiConexion.Codigo(a.SensorNombre));
                    sensor.Children.Add(UiDron.T(a.Ubicacion, 12, UiDron.Muted, null, false));
                    var ver = UiCultivo.Clic(UiDron.Fila(5, UiDron.I(IcoConexion.Ojo, UiDron.Primario, 14), UiDron.T("Ver detalle", 13, UiDron.Primario, FontWeight.SemiBold, false)),
                        () => _ = VerDetalleAsync(a));
                    return new Control[]
                    {
                        UiDron.T(UiConexion.Dia(a.Fecha), 13, UiDron.Texto, null, false),
                        UiDron.T(UiConexion.Hora(a.Fecha), 13, UiDron.Muted, null, false),
                        UiDron.T(a.Titulo, 13, UiDron.Texto, FontWeight.SemiBold, false),
                        UiConexion.BadgeTipo(a.Medida, a.Sensor),
                        sensor,
                        UiDron.T(a.Valor, 13, UiDron.Texto, FontWeight.Bold, false),
                        UiDron.T(a.Rango, 13, UiDron.Muted, null, false),
                        UiConexion.BadgeNivel(a.Nivel),
                        UiConexion.BadgeEstado(a.Resuelta),
                        ver,
                    };
                }).ToList();
                cuerpo = Tabla(new[] { "Fecha", "Hora", "Anomalía", "Tipo de sensor", "Sensor", "Valor registrado", "Rango permitido", "Nivel", "Estado", "Acción" },
                    "1*,0.9*,1.6*,1.2*,1*,1*,1.2*,1*,0.9*,1*", filas);
            }
        }
        alertasTabla.Child = UiConexion.Tarjeta("Registro de anomalías", null, cuerpo);
    }

    private async Task VerDetalleAsync(Anomalia a)
    {
        if (Ventana() is not Window ventana) return;
        var lista = lecturas.TryGetValue(a.Alerta.SensorId, out var l) ? l : null;
        var cambio = await new AnomaliaDetalleWindow(a, lista).ShowDialog<bool>(ventana);
        if (cambio) Pintar();
    }

    private async Task ExportarAsync(bool pdf)
    {
        if (TopLevel.GetTopLevel(this) is not TopLevel nivel) return;
        var lista = Filtrar(Anomalias());
        var extension = pdf ? "pdf" : "csv";
        var archivo = await nivel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Exportar registro de anomalías",
            SuggestedFileName = $"anomalias_{DateTime.Now:yyyyMMdd_HHmm}.{extension}",
            DefaultExtension = extension,
            FileTypeChoices = new[] { new FilePickerFileType(pdf ? "Documento PDF" : "Archivo CSV") { Patterns = new[] { $"*.{extension}" } } },
        });
        if (archivo == null) return;

        try
        {
            var filtros = string.Join(" · ", new[]
            {
                $"Tipo: {(cmbTipoAlerta.SelectedItem as ComboBoxItem)?.Content}",
                $"Nivel: {(cmbNivel.SelectedItem as ComboBoxItem)?.Content}",
                dpDesde.SelectedDate is DateTime d ? $"Desde {d:dd/MM/yyyy}" : null,
                dpHasta.SelectedDate is DateTime h ? $"Hasta {h:dd/MM/yyyy}" : null,
            }.Where(x => x != null));
            var bytes = pdf ? ExportadorAnomalias.Pdf(lista, filtros) : ExportadorAnomalias.Csv(lista);
            await using var flujo = await archivo.OpenWriteAsync();
            await flujo.WriteAsync(bytes);
            MostrarError(null);
        }
        catch (Exception ex)
        {
            MostrarError($"No se pudo exportar el registro: {ex.Message}");
        }
    }
}
