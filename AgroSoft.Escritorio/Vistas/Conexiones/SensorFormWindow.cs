using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia.Controls;

namespace AgroSoft.Escritorio.Vistas.Conexiones;

public class SensorFormWindow : VentanaModal
{
    private readonly List<SubLote> sublotes;
    private readonly TextBox txtNombre = Texto("Ej: Humedad suelo - Lote 1");
    private readonly ComboBox cmbTipo;
    private readonly ComboBox cmbProtocolo = Opciones(new (string, object?)[] { ("MQTT", "MQTT"), ("HTTP", "HTTP") });
    private readonly TextBox txtTopic = Texto("Ej: agrosoft/lote1/humedad");
    private readonly TextBox txtEndpoint = Texto("https://...");
    private readonly StackPanel campoTopic;
    private readonly StackPanel campoEndpoint;
    private readonly TextBox txtMinimo = Texto("0");
    private readonly TextBox txtMaximo = Texto("100");
    private readonly ComboBox cmbLote;
    private readonly ComboBox cmbSublote = Opciones(new (string, object?)[] { ("Sin sublote", null) });
    private readonly Button btnGuardar;
    private bool guardando;

    public SensorFormWindow(List<TipoSensor> tipos, List<Lote> lotes, List<SubLote> sublotes) : base("Nuevo sensor")
    {
        this.sublotes = sublotes;
        cmbTipo = Opciones(tipos.Select(t => ($"{t.Nombre} ({t.Unidad})", (object?)t.Id)));

        var opcionesLote = new List<(string, object?)> { ("Sin lote", null) };
        opcionesLote.AddRange(lotes.Select(l => (l.Nombre, (object?)l.Id)));
        cmbLote = Opciones(opcionesLote);

        if (tipos.Count == 0)
        {
            Cuerpo.Children.Add(UiDron.Aviso("Primero crea un tipo de sensor con el botón «Tipo de sensor».", "error"));
        }

        campoTopic = Campo("Tópico MQTT", txtTopic, true);
        campoEndpoint = Campo("URL del endpoint", txtEndpoint, true);

        cmbProtocolo.SelectionChanged += (_, _) => AlCambiarProtocolo();
        cmbLote.SelectionChanged += (_, _) => AlCambiarLote();

        Cuerpo.Children.Add(Campo("Nombre", txtNombre, true));
        Cuerpo.Children.Add(DosColumnas(Campo("Tipo de sensor", cmbTipo, true), Campo("Protocolo", cmbProtocolo, true)));
        Cuerpo.Children.Add(campoTopic);
        Cuerpo.Children.Add(campoEndpoint);
        Cuerpo.Children.Add(DosColumnas(Campo("Valor mínimo", txtMinimo, true), Campo("Valor máximo", txtMaximo, true)));
        Cuerpo.Children.Add(DosColumnas(Campo("Lote", cmbLote), Campo("Sublote", cmbSublote)));

        btnGuardar = UiDron.Btn("Guardar", "primary", Ico.Check, clic: () => _ = GuardarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnGuardar, btnCancelar));

        AlCambiarProtocolo();
    }

    private bool EsMqtt => Valor(cmbProtocolo) as string != "HTTP";

    private void AlCambiarProtocolo()
    {
        campoTopic.IsVisible = EsMqtt;
        campoEndpoint.IsVisible = !EsMqtt;
    }

    private void AlCambiarLote()
    {
        var loteId = Valor(cmbLote) as int?;
        cmbSublote.Items.Clear();
        cmbSublote.Items.Add(new ComboBoxItem { Content = "Sin sublote", Tag = null });
        foreach (var s in sublotes.Where(s => s.LoteId == loteId))
        {
            cmbSublote.Items.Add(new ComboBoxItem { Content = s.Nombre, Tag = s.Id });
        }
        cmbSublote.SelectedIndex = 0;
    }

    private async Task GuardarAsync()
    {
        if (guardando) return;
        MostrarError(null);

        var nombre = txtNombre.Text?.Trim() ?? string.Empty;
        var tipoId = Valor(cmbTipo) as int?;
        var minimo = Numero(txtMinimo.Text);
        var maximo = Numero(txtMaximo.Text);
        var topic = txtTopic.Text?.Trim() ?? string.Empty;
        var endpoint = txtEndpoint.Text?.Trim() ?? string.Empty;

        if (nombre.Length < 3) { MostrarError("El nombre debe tener al menos 3 caracteres."); return; }
        if (tipoId == null) { MostrarError("Elige el tipo de sensor."); return; }
        if (minimo == null || maximo == null) { MostrarError("Escribe el rango mínimo y máximo."); return; }
        if (minimo >= maximo) { MostrarError("El mínimo debe ser menor que el máximo."); return; }
        if (EsMqtt && topic.Length == 0) { MostrarError("Escribe el tópico MQTT."); return; }
        if (!EsMqtt && !endpoint.StartsWith("http", System.StringComparison.OrdinalIgnoreCase)) { MostrarError("Escribe una URL válida que empiece por http."); return; }
        if (SesionActual.Usuario is not { } sesion) { MostrarError("Tu sesión expiró. Vuelve a iniciar sesión."); return; }

        guardando = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Guardando...");

        var r = await ConexionesService.CrearSensorAsync(new
        {
            nombreSensor = nombre,
            tipoSensorId = tipoId.Value,
            protocolo = EsMqtt ? "MQTT" : "HTTP",
            mqttTopic = EsMqtt ? topic : null,
            endpointUrl = EsMqtt ? null : endpoint,
            valorMinimoSensor = minimo.Value,
            valorMaximoSensor = maximo.Value,
            loteId = Valor(cmbLote) as int?,
            subLoteId = Valor(cmbSublote) as int?,
            creadoPorUsuarioId = sesion.Id,
        });

        guardando = false;
        btnGuardar.IsEnabled = true;
        TextoBoton(btnGuardar, "Guardar");
        if (r.Ok) Close(true);
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo guardar el sensor." : r.Mensaje);
    }
}
