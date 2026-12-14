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
using Avalonia.VisualTree;

namespace AgroSoft.Escritorio.Vistas.Conexiones;

public class ConexionesView : UserControl
{
    private static readonly string[] Medidas = { "temperatura", "humedad", "humedad_suelo", "uv", "luminosidad" };
    /// <summary>Lecturas en vivo que se conservan en memoria por sensor (por si el backend aún no las guardó).</summary>
    private static readonly TimeSpan VentanaVivo = TimeSpan.FromHours(3);
    /// <summary>Historial que se pide al backend: el rango más largo de la gráfica es 7 días.</summary>
    private static readonly TimeSpan Historial = TimeSpan.FromDays(7);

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
    /// <summary>Medida elegida en la gráfica ("temperatura", "humedad"...). Null: todos los sensores.</summary>
    private string? medidaGrafica;
    /// <summary>Modo de la gráfica: "vivo" (por defecto), "minuto" o "24h".</summary>
    private string modoGrafica = "vivo";
    /// <summary>Series ocultadas desde la leyenda.</summary>
    private readonly HashSet<string> seriesOcultas = new();
    private bool cargando = true;
    private bool visible = true;
    private (string Texto, bool Ok)? avisoProtocolos;
    private readonly HashSet<int> probando = new();

    private readonly PanelEnVivo enVivo = new();
    private readonly DispatcherTimer repintadoVivo = new() { Interval = TimeSpan.FromSeconds(5) };
    private readonly Dictionary<int, (double Valor, DateTime Fecha)> ultimoVivo = new();
    private readonly Dictionary<int, List<LecturaSensor>> lecturasVivo = new();
    private bool repintarPendiente;
    private readonly ComboBox comboGrafica;
    private readonly GraficaTiempo grafica = new(300);
    private readonly Border contenedorSubtitulo = new();
    /// <summary>Refresca solo la gráfica (no todo el panel): cada 1 s en vivo, más espaciado en los otros modos.</summary>
    private readonly DispatcherTimer refrescoGrafica = new() { Interval = TimeSpan.FromSeconds(1) };
    private int ticksGrafica;
    private string firmaLeyenda = string.Empty;
    /// <summary>Texto de cada elemento de la leyenda, para actualizar su valor actual sin reconstruirla.</summary>
    private readonly Dictionary<string, TextBlock> textosLeyenda = new();

    /// <summary>Grupo de la dona cuyo detalle está abierto (ver <see cref="DonaSensores"/>), o null.</summary>
    private int? grupoDona;
    /// <summary>Tarjeta de la dona pintada (contenido intercambiable) y sus piezas, para abrir o cerrar el detalle sin repintar todo.</summary>
    private Border? hostDona;
    private DonaSensores? donaActual;
    private Control? panelGrupoDona;
    private ScrollViewer? scrollGrupoDona;
    private Vector desplazamientoGrupoDona;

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

        contenedorGrafica.Child = grafica;
        comboGrafica = VentanaModal.Opciones(new (string, object?)[] { ("Todos los sensores", null) }
            .Concat(SeriesGrafica.Select(s => (s.Nombre, (object?)s.Medida))));
        comboGrafica.MinWidth = 180;
        comboGrafica.HorizontalAlignment = HorizontalAlignment.Left;
        comboGrafica.SelectionChanged += (_, _) =>
        {
            if (comboGrafica.SelectedIndex < 0) return;
            medidaGrafica = VentanaModal.Valor(comboGrafica) as string;
            // Elegir un sensor en el selector siempre lo muestra, aunque se hubiera ocultado en la leyenda.
            if (medidaGrafica != null) seriesOcultas.Remove(medidaGrafica);
            ActualizarGrafica();
        };
        refrescoGrafica.Tick += (_, _) => TickGrafica();
        // Clic fuera del detalle de la dona (y fuera de la dona y su leyenda): se cierra. Solo se oculta, sin repintar,
        // para no quitar del árbol el control que recibe el clic.
        AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (grupoDona == null || e.Source is not Visual origen) return;
            if (hostDona != null && hostDona.IsVisualAncestorOf(origen)) return;
            CerrarGrupoDona();
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);

        reloj.Tick += (_, _) => _ = RefrescarAsync();
        reloj.Start();

        var mqtt = MqttService.Instancia;
        mqtt.MensajeRecibido += AlRecibirMqtt;
        mqtt.EstadoCambiado += AlCambiarEstadoMqtt;
        repintadoVivo.Tick += (_, _) => RepintarVivo();
        repintadoVivo.Start();
        refrescoGrafica.Start();
        HistorialLecturas.Cambiado += AlCambiarHistorial;

        DetachedFromVisualTree += (_, _) =>
        {
            visible = false;
            reloj.Stop();
            repintadoVivo.Stop();
            refrescoGrafica.Stop();
            mqtt.MensajeRecibido -= AlRecibirMqtt;
            mqtt.EstadoCambiado -= AlCambiarEstadoMqtt;
            HistorialLecturas.Cambiado -= AlCambiarHistorial;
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

    /// <summary>Se guardó un registro de 5 min (o cambiaron los datos de prueba): solo se actualiza la gráfica.</summary>
    private void AlCambiarHistorial() => Dispatcher.UIThread.Post(() =>
    {
        if (!visible || cargando || pestana != "Panel") return;
        ActualizarGrafica();
    });

    private void AlCambiarEstadoMqtt(string estado) => Dispatcher.UIThread.Post(() =>
    {
        if (visible) enVivo.EstadoBroker(estado);
    });

    private void AplicarLectura(LecturaTelemetria lectura)
    {
        if (!visible) return;
        var conexionEnVivo = ConexionEnVivo.Actual;
        var vinculados = ConexionEnVivo.SensoresVinculados;
        // La gráfica no depende de esto: se refresca sola con su propio temporizador (LecturasVivo).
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
        if (comboGrafica.IsDropDownOpen) return;
        // Con el mouse sobre la dona o su detalle no se repinta (se perdería el resaltado y el tooltip); se hace al salir.
        if (hostDona?.IsPointerOver == true) return;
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
                boton.PointerEntered += (_, _) => texto.Foreground = UiDron.Tc(UiDron.Primario);
                boton.PointerExited += (_, _) => texto.Foreground = UiDron.Tc("#992D7A3E");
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

    /// <summary>
    /// Única fuente de conteo para la tarjeta «Sensores conectados» y la dona «Estado de sensores».
    /// Las alertas solo existen en sensores conectados (<see cref="SensorIot.Alerta"/> exige EnLinea),
    /// así que Total = Conectados + Desconectados y Conectados = Normales + ConAlerta.
    /// </summary>
    private (int Total, int Conectados, int Desconectados, int Normales, int ConAlerta) ConteoSensores()
    {
        var conectados = sensores.Count(s => s.EnLinea);
        var conAlerta = sensores.Count(s => s.EnLinea && s.Alerta);
        return (sensores.Count, conectados, sensores.Count - conectados, conectados - conAlerta, conAlerta);
    }

    private void PintarPanel()
    {
        var conteo = ConteoSensores();
        var enLinea = conteo.Conectados;
        var desconectados = conteo.Desconectados;
        var punto = new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(4), Background = UiDron.C(desconectados > 0 ? "#9CA3AF" : "#10B981"), VerticalAlignment = VerticalAlignment.Center };
        var extra = UiDron.Fila(5, punto, UiDron.T($"{desconectados} desconectado{(desconectados == 1 ? string.Empty : "s")}", 12, UiDron.Muted, envolver: false));

        contenido.Children.Add(UiDron.Rejilla(4, 16, new[]
        {
            UiConexion.Indicador(IcoConexion.Wifi, "#E8F5EA", UiDron.Primario, "Sensores conectados", $"{enLinea} / {conteo.Total}", extra),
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

    private static string UnidadMedida(string medida) => medida switch
    {
        "temperatura" => "°C",
        "humedad" or "humedad_suelo" => "%",
        "uv" => "índice UV",
        "luminosidad" => "lux",
        _ => string.Empty,
    };

    private static readonly (string Clave, string Texto)[] ModosGrafica = { ("vivo", "En vivo"), ("minuto", "Por minuto"), ("24h", "Últimas 24 h") };

    /// <summary>Series de la gráfica, en el orden del selector y de la leyenda.</summary>
    private static readonly (string Medida, string Nombre)[] SeriesGrafica =
    {
        ("temperatura", "Temperatura"), ("humedad", "Humedad del aire"), ("humedad_suelo", "Humedad del suelo"), ("uv", "Radiación UV"),
    };

    private static string NombreSerie(string medida) => SeriesGrafica.FirstOrDefault(s => s.Medida == medida).Nombre ?? UiConexion.NombreMedida(medida);

    private Control TarjetaGrafica()
    {
        // Los controles de la tarjeta son fijos (se crean una vez): el repintado del panel solo los vuelve a colocar,
        // así el selector conserva su valor y la gráfica no pierde el tooltip.
        UiConexion.Quitar(contenedorSubtitulo);
        UiConexion.Quitar(comboGrafica);
        UiConexion.Quitar(contenedorRango);
        UiConexion.Quitar(contenedorGrafica);
        UiConexion.Quitar(contenedorLeyenda);
        UiConexion.Quitar(contenedorAvisoPrueba);

        var titulo = new StackPanel { Spacing = 2 };
        titulo.Children.Add(UiDron.T("Lecturas de sensores", 17, UiDron.Texto, FontWeight.Bold));
        titulo.Children.Add(contenedorSubtitulo);

        // Título y subtítulo en su propia fila (ancho completo, sin cortes de palabra); debajo, el selector y los modos,
        // que pasan a otra línea si la tarjeta es angosta.
        var controles = new WrapPanel { ItemSpacing = 8, LineSpacing = 8, Margin = new Thickness(0, 12, 0, 0) };
        controles.Children.Add(comboGrafica);
        controles.Children.Add(contenedorRango);
        var cabecera = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        cabecera.Children.Add(titulo);
        cabecera.Children.Add(controles);

        var panel = new StackPanel();
        panel.Children.Add(cabecera);
        panel.Children.Add(contenedorAvisoPrueba);
        panel.Children.Add(contenedorGrafica);
        panel.Children.Add(contenedorLeyenda);
#if DEBUG
        panel.Children.Add(BotonesPrueba());
#endif
        PintarModo();
        ActualizarGrafica();
        return UiDron.Card(panel, new Thickness(20));
    }

    private readonly Border contenedorAvisoPrueba = new() { Margin = new Thickness(0, 0, 0, 8), IsVisible = false };

#if DEBUG
    /// <summary>SOLO DEBUG: genera o borra datos inventados (archivo aparte, marcado como PRUEBA).</summary>
    private Control BotonesPrueba()
    {
        var estado = UiDron.T(string.Empty, 12, UiDron.Muted, envolver: false);
        var generar = UiDron.Btn("Generar datos de prueba (30 días)", "outline", null, true, () =>
        {
            var n = HistorialLecturas.GenerarPrueba();
            estado.Text = modoGrafica == "vivo"
                ? $"{n} registros de prueba creados. Se ven en «Por minuto» y «Últimas 24 h» (En vivo solo muestra lecturas MQTT)."
                : $"{n} registros de prueba creados.";
        });
        var borrar = UiDron.Btn("Borrar datos de prueba", "outline", null, true, () =>
        {
            HistorialLecturas.BorrarPrueba();
            estado.Text = "Datos de prueba borrados.";
        });
        var fila = UiDron.Fila(8, UiDron.Badge("DEBUG", "#FEF3C7", "#92400E"), generar, borrar, estado);
        fila.Margin = new Thickness(0, 12, 0, 0);
        return fila;
    }
#endif

    /// <summary>Selector de modo (En vivo | Por minuto | Últimas 24 h) y subtítulo que lo describe.</summary>
    private void PintarModo()
    {
        var fila = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
        foreach (var (clave, texto) in ModosGrafica)
        {
            var activo = clave == modoGrafica;
            var opcion = new Border
            {
                Padding = new Thickness(10, 5),
                CornerRadius = new CornerRadius(6),
                Background = activo ? Brushes.White : Brushes.Transparent,
                BoxShadow = activo ? BoxShadows.Parse("0 1 2 0 #14000000") : default,
                Child = UiDron.T(texto, 12, activo ? UiDron.Primario : UiDron.Muted, FontWeight.SemiBold, false),
            };
            fila.Children.Add(UiCultivo.Clic(opcion, () =>
            {
                if (modoGrafica == clave) return;
                modoGrafica = clave;
                ticksGrafica = 0;
                PintarModo();
                ActualizarGrafica();
            }));
        }
        contenedorRango.Background = UiDron.C(UiDron.MutedFondo);
        contenedorRango.CornerRadius = new CornerRadius(8);
        contenedorRango.Padding = new Thickness(3);
        contenedorRango.VerticalAlignment = VerticalAlignment.Center;
        contenedorRango.Child = fila;

        var (subtitulo, enVivoActivo) = modoGrafica switch
        {
            "vivo" => ($"En vivo · últimos {LecturasVivo.VentanaVivo.TotalMinutes:0} min · una lectura cada ~2 s · hora de Colombia", true),
            "minuto" => ($"Promedio por minuto · últimas {LecturasVivo.VentanaPorMinuto.TotalHours:0} h · hora de Colombia", false),
            _ => ($"Promedio cada {HistorialLecturas.MinutosIntervalo} min · últimas 24 h · hora de Colombia", false),
        };
        var punto = new Border
        {
            Width = 8, Height = 8, CornerRadius = new CornerRadius(4), VerticalAlignment = VerticalAlignment.Center,
            Background = UiDron.C(enVivoActivo ? "#10B981" : "#9CA3AF"),
        };
        // El subtítulo envuelve por palabras (no se recorta) cuando la tarjeta es angosta.
        punto.VerticalAlignment = VerticalAlignment.Top;
        punto.Margin = new Thickness(0, 5, 6, 0);
        var textoSubtitulo = UiDron.T(subtitulo, 12, UiDron.Muted);
        var filaSubtitulo = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        filaSubtitulo.Children.Add(punto);
        Grid.SetColumn(textoSubtitulo, 1);
        filaSubtitulo.Children.Add(textoSubtitulo);
        contenedorSubtitulo.Child = filaSubtitulo;
    }

    /// <summary>Cada segundo: en vivo repinta siempre; por minuto cada 5 s; últimas 24 h cada 30 s (y al guardarse un registro).</summary>
    private void TickGrafica()
    {
        if (!visible || cargando || pestana != "Panel" || TopLevel.GetTopLevel(grafica) == null) return;
        ticksGrafica++;
        // El valor actual de la leyenda se refresca cada segundo en cualquier modo.
        foreach (var (medida, texto) in textosLeyenda) texto.Text = TextoLeyenda(medida);
        var cada = modoGrafica switch { "vivo" => 1, "minuto" => 5, _ => 30 };
        if (ticksGrafica % cada == 0) ActualizarGrafica();
    }

    /// <summary>Recalcula los datos y los pasa a la gráfica existente (sin recrearla).</summary>
    private void ActualizarGrafica()
    {
        grafica.Datos = DatosGrafica(out var medidasLeyenda, out var hayPrueba);
        if (hayPrueba != contenedorAvisoPrueba.IsVisible)
        {
            contenedorAvisoPrueba.Child = hayPrueba
                ? UiDron.Aviso("Esta gráfica incluye DATOS DE PRUEBA inventados (solo Debug). Bórralos con «Borrar datos de prueba».", "aviso")
                : null;
            contenedorAvisoPrueba.IsVisible = hayPrueba;
        }
        PintarLeyenda(medidasLeyenda);
    }

    /// <summary>Leyenda clicable: cada elemento muestra u oculta su serie. Solo se reconstruye si cambia algo.</summary>
    private void PintarLeyenda(List<string> medidas)
    {
        var firma = string.Join(",", medidas.Select(m => m + (seriesOcultas.Contains(m) ? "-" : "+")));
        if (firma == firmaLeyenda && contenedorLeyenda.Child != null)
        {
            // Misma estructura: solo se refresca el valor actual de cada serie.
            foreach (var medida in medidas)
                if (textosLeyenda.TryGetValue(medida, out var t)) t.Text = TextoLeyenda(medida);
            return;
        }
        firmaLeyenda = firma;
        textosLeyenda.Clear();

        var panel = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, ItemSpacing = 8, LineSpacing = 4 };
        foreach (var medida in medidas)
        {
            var oculta = seriesOcultas.Contains(medida);
            var color = UiConexion.ColorSerie(medida);
            var muestra = new Border
            {
                Width = 16, Height = 3, CornerRadius = new CornerRadius(1.5), VerticalAlignment = VerticalAlignment.Center,
                Background = UiDron.C(oculta ? "#D1D5DB" : color),
            };
            var texto = UiDron.T(TextoLeyenda(medida), 13, oculta ? "#9CA3AF" : color, FontWeight.Medium, false);
            textosLeyenda[medida] = texto;
            if (oculta) texto.TextDecorations = TextDecorations.Strikethrough;
            var item = new Border
            {
                Padding = new Thickness(8, 4),
                CornerRadius = new CornerRadius(6),
                Background = Brushes.Transparent,
                Child = UiDron.Fila(6, muestra, texto),
            };
            ToolTip.SetTip(item, oculta ? "Clic para mostrar esta serie" : "Clic para ocultar esta serie");
            panel.Children.Add(UiCultivo.Clic(item, () =>
            {
                if (!seriesOcultas.Remove(medida)) seriesOcultas.Add(medida);
                ActualizarGrafica();
            }));
        }
        contenedorLeyenda.Child = panel;
    }

    /// <summary>Nombre de la serie y su valor actual (el mismo de las tarjetas de arriba), p. ej. «Humedad del suelo 16 %».</summary>
    private string TextoLeyenda(string medida)
    {
        var actual = Actual(medida);
        return actual == "—" ? $"{NombreSerie(medida)} — {UnidadMedida(medida)}".TrimEnd() : $"{NombreSerie(medida)} {actual}";
    }

    /// <summary>
    /// En vivo: lecturas crudas de los últimos 10 min (buffer en memoria).
    /// Por minuto: promedios de 1 min de las últimas 2 h; lo que no esté en memoria (p. ej. antes de abrir la app) sale del historial de 5 min.
    /// Últimas 24 h: historial de 5 min + el intervalo en curso. Todo en hora de Colombia.
    /// </summary>
    private DatosGraficaTiempo DatosGrafica(out List<string> medidasLeyenda, out bool hayPrueba)
    {
        var ahoraUtc = DateTime.UtcNow;
        TimeSpan ventana, marcas, hueco;
        string formato, vacio;
        switch (modoGrafica)
        {
            case "vivo":
                ventana = LecturasVivo.VentanaVivo;
                marcas = TimeSpan.FromMinutes(1);
                hueco = TimeSpan.FromSeconds(10);
                formato = "HH:mm:ss";
                vacio = "Esperando lecturas de la estación por MQTT…";
                break;
            case "minuto":
                ventana = LecturasVivo.VentanaPorMinuto;
                marcas = TimeSpan.FromMinutes(15);
                hueco = TimeSpan.FromMinutes(3 * LecturasVivo.MinutosPorPunto);
                formato = "HH:mm";
                vacio = "Sin lecturas en las últimas horas";
                break;
            default:
                ventana = TimeSpan.FromHours(24);
                marcas = TimeSpan.FromHours(3);
                hueco = HistorialLecturas.Intervalo * 3;
                formato = "HH:mm";
                vacio = "Sin lecturas en las últimas 24 h";
                break;
        }
        var desdeUtc = ahoraUtc - ventana;

        List<RegistroMuestreo>? historial = null;
        if (modoGrafica != "vivo")
        {
            historial = HistorialLecturas.Desde(desdeUtc - HistorialLecturas.Intervalo);
            historial.AddRange(MuestreoLecturas.Instancia.EnCurso());
        }
        var conPrueba = false;

        List<PuntoLectura> Puntos(string medida)
        {
            if (historial == null) return LecturasVivo.Crudas(medida, desdeUtc - hueco);

            // Un punto por intervalo: si hay varios registros del mismo (p. ej. tras reiniciar la app), se promedian por muestras.
            var guardados = historial.Where(r => r.Sensor == medida)
                .GroupBy(r => r.Fecha)
                .Select(g =>
                {
                    conPrueba |= g.Any(r => r.Prueba);
                    var peso = g.Sum(r => Math.Max(r.Muestras, 1));
                    var minutosRegistro = g.First().Minutos > 0 ? g.First().Minutos : HistorialLecturas.MinutosIntervalo;
                    return new PuntoLectura(g.Key, g.Sum(r => r.Promedio * Math.Max(r.Muestras, 1)) / peso, minutosRegistro);
                });
            if (modoGrafica != "minuto") return guardados.OrderBy(p => p.Utc).ToList();

            var memoria = LecturasVivo.PorMinuto(medida, desdeUtc - TimeSpan.FromMinutes(LecturasVivo.MinutosPorPunto));
            var corte = memoria.Count > 0 ? memoria[0].Utc : DateTime.MaxValue;
            return guardados.Where(p => p.Utc + TimeSpan.FromMinutes(p.Minutos) <= corte).Concat(memoria).OrderBy(p => p.Utc).ToList();
        }

        medidasLeyenda = medidaGrafica is string elegida ? new List<string> { elegida } : SeriesGrafica.Select(s => s.Medida).ToList();
        var visibles = medidasLeyenda.Where(m => !seriesOcultas.Contains(m)).ToList();
        // El UV va en el eje derecho solo si comparte la gráfica con otras series.
        var uvDerecha = visibles.Count > 1 && visibles.Contains("uv");
        var desde = HoraColombia.De(desdeUtc);
        var series = visibles.Select(m => new SerieTiempo(m, NombreSerie(m), UiConexion.ColorSerie(m), UnidadMedida(m), uvDerecha && m == "uv",
            Puntos(m).Select(p => new PuntoSerie(HoraColombia.De(p.Utc), p.Valor, p.Minutos)).ToList())).ToList();
        hayPrueba = conPrueba;

        List<double> Valores(Func<SerieTiempo, bool> filtro) =>
            series.Where(filtro).SelectMany(s => s.Puntos).Where(p => p.Hora >= desde).Select(p => p.Valor).ToList();

        double? limiteMin = null, limiteMax = null;
        EjeTiempoY izquierdo;
        EjeTiempoY? derecho = null;
        if (visibles.Count == 1)
        {
            var sola = visibles[0];
            if (medidaGrafica != null)
            {
                var sensor = sensores.Where(s => s.Medida == sola).OrderBy(s => s.Nombre, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
                limiteMin = sensor?.ValorMinimoSensor;
                limiteMax = sensor?.ValorMaximoSensor;
            }
            izquierdo = EjeSensor(sola, Valores(_ => true), limiteMin, limiteMax);
        }
        else
        {
            var unidades = series.Where(s => !s.EjeDerecho).Select(s => s.Unidad).Distinct().ToList();
            izquierdo = EjeFijo(Valores(s => !s.EjeDerecho), 0, 100, 20, unidades.Count > 0 ? string.Join(" · ", unidades) : "°C · %");
            if (uvDerecha) derecho = EjeFijo(Valores(s => s.EjeDerecho), 0, 12, 2, "Índice UV");
        }

        return new DatosGraficaTiempo(desde, HoraColombia.De(ahoraUtc), marcas, formato, hueco, series, izquierdo, derecho,
            limiteMin, limiteMax, vacio);
    }

    /// <summary>
    /// Escala fija y con sentido por sensor, para que el ruido de los sensores no parezca una variación enorme:
    /// humedades 0–100 %, UV 0–12; la temperatura se centra en los datos pero abarca al menos 10 °C.
    /// </summary>
    private static EjeTiempoY EjeSensor(string medida, List<double> valores, double? limiteMin, double? limiteMax)
    {
        var conLimites = valores.Concat(new[] { limiteMin, limiteMax }.OfType<double>()).ToList();
        return medida switch
        {
            "humedad" or "humedad_suelo" => EjeFijo(conLimites, 0, 100, 20, "%"),
            "uv" => EjeFijo(conLimites, 0, 12, 2, "Índice UV"),
            "temperatura" => EjeCentrado(conLimites, 10, "°C"),
            _ => EjeCentrado(conLimites, 10, UnidadMedida(medida)),
        };
    }

    /// <summary>Rango fijo [min, max] que solo se amplía (de a un paso) si algún valor se sale.</summary>
    private static EjeTiempoY EjeFijo(List<double> valores, double min, double max, double paso, string titulo)
    {
        if (valores.Count > 0)
        {
            while (valores.Max() > max) max += paso;
            while (valores.Min() < min) min -= paso;
        }
        return new EjeTiempoY(min, max, paso, titulo);
    }

    /// <summary>Rango alrededor de los datos con un ancho mínimo, en pasos redondos.</summary>
    private static EjeTiempoY EjeCentrado(List<double> valores, double anchoMinimo, string titulo)
    {
        if (valores.Count == 0) return new EjeTiempoY(0, 40, 10, titulo);
        double bajo = valores.Min(), alto = valores.Max();
        var centro = (bajo + alto) / 2;
        var ancho = Math.Max(alto - bajo, anchoMinimo) * 1.2;
        var paso = new[] { 0.5, 1, 2, 2.5, 5, 10, 20, 25, 50, 100 }.First(p => ancho / p <= 6);
        var min = Math.Floor((centro - ancho / 2) / paso) * paso;
        var max = Math.Ceiling((centro + ancho / 2) / paso) * paso;
        return new EjeTiempoY(min, max, paso, titulo);
    }

    private Control TarjetaDona()
    {
        hostDona = new Border();
        PintarDona();
        return UiDron.Card(hostDona, new Thickness(20));
    }

    /// <summary>Sensores de cada grupo de la dona, con la misma regla que <see cref="ConteoSensores"/>.</summary>
    private List<SensorIot> SensoresDeGrupo(int grupo) => sensores
        .Where(s => grupo switch
        {
            DonaSensores.Normales => s.EnLinea && !s.Alerta,
            DonaSensores.ConAlerta => s.EnLinea && s.Alerta,
            _ => !s.EnLinea,
        })
        .OrderBy(s => Array.IndexOf(Medidas, s.Medida) is var i && i >= 0 ? i : 9)
        .ThenBy(s => s.Nombre, StringComparer.OrdinalIgnoreCase)
        .ToList();

    /// <summary>(Re)construye el contenido de la tarjeta de la dona, con el detalle encima si hay un grupo abierto.</summary>
    private void PintarDona()
    {
        if (hostDona == null) return;
        if (scrollGrupoDona != null) desplazamientoGrupoDona = scrollGrupoDona.Offset;
        var c = ConteoSensores();

        var panel = new StackPanel { Spacing = 2 };
        panel.Children.Add(UiDron.T("Estado de sensores", 17, UiDron.Texto, FontWeight.Bold));
        panel.Children.Add(UiDron.T("Distribución actual · clic en un tramo para ver sus sensores", 12, UiDron.Muted));
        var dona = new DonaSensores(c.Normales, c.Desconectados, c.ConAlerta, 190)
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 28, 0, 24),
            Seleccionado = grupoDona,
        };
        dona.TramoClic += AbrirGrupoDona;
        donaActual = dona;
        panel.Children.Add(dona);
        // Resumen igual al de la tarjeta de arriba y una entrada por cada color de la dona (mismos colores).
        var resumen = UiDron.T($"{c.Conectados} / {c.Total} conectados · {c.Desconectados} desconectado{(c.Desconectados == 1 ? string.Empty : "s")}",
            12, UiDron.Muted, FontWeight.Medium, false);
        resumen.HorizontalAlignment = HorizontalAlignment.Center;
        resumen.Margin = new Thickness(0, 0, 0, 8);
        panel.Children.Add(resumen);
        var leyenda = new StackPanel { Spacing = 2, HorizontalAlignment = HorizontalAlignment.Center };
        for (var g = 0; g < 3; g++)
        {
            var grupo = g;
            var item = new Border
            {
                Padding = new Thickness(8, 3),
                CornerRadius = new CornerRadius(6),
                Background = grupoDona == grupo ? UiDron.C(UiDron.MutedFondo) : Brushes.Transparent,
                Child = UiConexion.Leyenda(new[] { ($"{DonaSensores.NombresGrupo[grupo]} ({dona.Cantidad(grupo)})", DonaSensores.ColoresGrupo[grupo]) }, 12),
            };
            ToolTip.SetTip(item, "Clic para ver los sensores de este grupo");
            item.PointerEntered += (_, _) =>
            {
                dona.Resaltado = grupo;
                if (grupoDona != grupo) item.Background = UiDron.C("#F3F6F2");
            };
            item.PointerExited += (_, _) =>
            {
                dona.Resaltado = null;
                if (grupoDona != grupo) item.Background = Brushes.Transparent;
            };
            leyenda.Children.Add(UiCultivo.Clic(item, () => AbrirGrupoDona(grupo)));
        }
        panel.Children.Add(leyenda);

        var capas = new CapaDetalle();
        capas.Children.Add(panel);
        panelGrupoDona = null;
        scrollGrupoDona = null;
        if (grupoDona is int abierto)
        {
            panelGrupoDona = PanelGrupoDona(abierto);
            capas.Children.Add(panelGrupoDona);
        }
        hostDona.Child = capas;
        if (scrollGrupoDona is { } sv)
        {
            var offset = desplazamientoGrupoDona;
            Dispatcher.UIThread.Post(() => sv.Offset = offset, DispatcherPriority.Loaded);
        }
    }

    private void AbrirGrupoDona(int grupo)
    {
        if (grupoDona != grupo) desplazamientoGrupoDona = default;
        grupoDona = grupo;
        scrollGrupoDona = null;
        PintarDona();
    }

    private void CerrarGrupoDona()
    {
        grupoDona = null;
        scrollGrupoDona = null;
        if (panelGrupoDona != null) panelGrupoDona.IsVisible = false;
        if (donaActual != null) donaActual.Seleccionado = null;
        // El resto (fondo de la leyenda) se actualiza en el siguiente repintado; se agenda uno ligero.
        Dispatcher.UIThread.Post(PintarDona, DispatcherPriority.Background);
    }

    /// <summary>Detalle de un grupo: nombre, valor actual con unidad y, si tiene alerta, el motivo.</summary>
    private Control PanelGrupoDona(int grupo)
    {
        var lista = SensoresDeGrupo(grupo);
        var color = DonaSensores.ColoresGrupo[grupo];

        var punto = new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Background = UiDron.C(color), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
        var titulo = UiDron.T($"{DonaSensores.NombresGrupo[grupo]} ({lista.Count})", 14, UiDron.Texto, FontWeight.Bold);
        var cerrar = UiDron.Btn(string.Empty, "ghost", Ico.X, true, CerrarGrupoDona);
        cerrar.Padding = new Thickness(4);
        cerrar.VerticalAlignment = VerticalAlignment.Top;
        ToolTip.SetTip(cerrar, "Cerrar");
        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
        cabecera.Children.Add(punto);
        Grid.SetColumn(titulo, 1);
        cabecera.Children.Add(titulo);
        Grid.SetColumn(cerrar, 2);
        cabecera.Children.Add(cerrar);

        Control cuerpo;
        if (lista.Count == 0)
        {
            var vacio = grupo switch
            {
                DonaSensores.Normales => "No hay sensores conectados sin alerta",
                DonaSensores.ConAlerta => "No hay sensores con alerta",
                _ => "No hay sensores desconectados",
            };
            var texto = UiDron.T(vacio, 13, UiDron.Muted);
            texto.HorizontalAlignment = HorizontalAlignment.Center;
            texto.TextAlignment = TextAlignment.Center;
            texto.Margin = new Thickness(0, 24);
            cuerpo = texto;
        }
        else
        {
            var filas = new StackPanel();
            for (var i = 0; i < lista.Count; i++)
            {
                var s = lista[i];
                var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
                var textos = new StackPanel { Spacing = 2 };
                textos.Children.Add(UiDron.T(s.Nombre, 13, UiDron.Texto, FontWeight.SemiBold));
                textos.Children.Add(UiDron.T(DetalleSensorDona(s), 12, s.Alerta ? "#B91C1C" : UiDron.Muted));
                fila.Children.Add(textos);
                var valor = UiDron.T(ValorSensorDona(s), 13, s.Alerta ? "#B91C1C" : s.EnLinea ? UiDron.Texto : UiDron.Muted, FontWeight.Bold, false);
                valor.VerticalAlignment = VerticalAlignment.Top;
                valor.Margin = new Thickness(10, 0, 0, 0);
                Grid.SetColumn(valor, 1);
                fila.Children.Add(valor);
                var borde = new Border
                {
                    Padding = new Thickness(0, 8),
                    BorderBrush = UiDron.C("#EEF2EC"),
                    BorderThickness = new Thickness(0, i == 0 ? 0 : 1, 0, 0),
                    Background = Brushes.Transparent,
                    Child = fila,
                };
                ToolTip.SetTip(borde, "Clic para abrir el sensor");
                filas.Children.Add(UiCultivo.Clic(borde, () => _ = AbrirSensorAsync(s)));
            }
            scrollGrupoDona = new ScrollViewer { Content = filas, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
            cuerpo = scrollGrupoDona;
        }

        var contenidoPanel = new DockPanel();
        DockPanel.SetDock(cabecera, Dock.Top);
        contenidoPanel.Children.Add(cabecera);
        contenidoPanel.Children.Add(cuerpo);
        return new Border
        {
            Background = Brushes.White,
            BorderBrush = UiDron.C("#E5E7EB"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            BoxShadow = BoxShadows.Parse("0 6 18 0 #22000000"),
            Padding = new Thickness(14, 12),
            Child = contenidoPanel,
        };
    }

    /// <summary>Valor actual con unidad; desconectado: «—».</summary>
    private static string ValorSensorDona(SensorIot s) =>
        s.EnLinea && s.UltimoValor is double v ? UiConexion.ConUnidad(v, s.Decimales ?? 1, s.Unidad) : "—";

    /// <summary>Segunda línea: motivo de la alerta (p. ej. «Humedad del suelo 3 % · por debajo del mínimo 20 %»), o tipo y ubicación.</summary>
    private string DetalleSensorDona(SensorIot s)
    {
        var medida = UiConexion.NombreMedida(s.Medida, s);
        if (s.Alerta && s.UltimoValor is double v)
        {
            var dec = s.Decimales ?? 1;
            var motivo = s.ValorMinimoSensor is double min && v < min
                ? $"por debajo del mínimo {UiConexion.ConUnidad(min, dec, s.Unidad)}"
                : s.ValorMaximoSensor is double max ? $"por encima del máximo {UiConexion.ConUnidad(max, dec, s.Unidad)}" : "fuera de rango";
            return $"{medida} {UiConexion.ConUnidad(v, dec, s.Unidad)} · {motivo}";
        }
        if (!s.EnLinea) return $"{medida} · {Ubicacion(s)} · última lectura: {UiConexion.Hace(s.UltimaMedicion).ToLowerInvariant()}";
        return $"{medida} · {Ubicacion(s)}";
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
