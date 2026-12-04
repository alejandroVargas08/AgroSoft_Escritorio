using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Conexiones;

public class ConexionFormWindow : VentanaModal
{
    private readonly ConexionIot? conexion;
    private readonly ExtrasConexion extras;

    private readonly TextBox txtNombre;
    private readonly ComboBox cmbProtocolo;

    private readonly TextBox txtBroker;
    private readonly TextBox txtPuerto;
    private readonly TextBox txtClientId;
    private readonly TextBox txtUsuario;
    private readonly TextBox txtContrasena;
    private readonly ComboBox cmbQos;
    private readonly ToggleSwitch swTls;
    private readonly TextBox txtSuscripcion;
    private readonly TextBox txtPublicacion;

    private readonly TextBox txtUrl;
    private readonly ComboBox cmbMetodo;
    private readonly ComboBox cmbAutenticacion;
    private readonly TextBox txtIntervalo;
    private readonly ComboBox cmbFormato;
    private readonly TextBox txtHttpUsuario;
    private readonly TextBox txtHttpClave;
    private readonly StackPanel campoHttpUsuario;
    private readonly StackPanel campoHttpClave;

    private readonly StackPanel bloqueMqtt = new() { Spacing = 12 };
    private readonly StackPanel bloqueHttp = new() { Spacing = 12 };
    private readonly List<(CheckBox Casilla, int Id)> casillas = new();
    private readonly Border resultado = new() { IsVisible = false, CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 10) };
    private readonly Button btnProbar;
    private readonly Button btnGuardar;
    private bool ocupado;

    public ConexionFormWindow(ConexionIot? conexion, List<SensorIot> sensores) : base(conexion == null ? "Nueva conexión" : "Editar conexión")
    {
        this.conexion = conexion;
        extras = conexion == null ? new ExtrasConexion() : ConexionesLocal.Extras(conexion.Id);
        Width = 560;

        var esHttp = conexion?.EsHttp == true;
        txtNombre = Texto("Ej. Broker principal", conexion?.Nombre);
        cmbProtocolo = Opciones(new (string, object?)[] { ("MQTT", "MQTT"), ("HTTP", "HTTP") }, esHttp ? "HTTP" : "MQTT");

        txtBroker = Texto("broker.hivemq.com", esHttp ? "broker.hivemq.com" : conexion?.Agente ?? "broker.hivemq.com");
        txtPuerto = Texto("1883", esHttp ? "1883" : (conexion?.Puerto ?? 1883).ToString());
        txtClientId = Texto("agrosoft-client-01", extras.ClientId);
        txtUsuario = Texto(conexion == null ? "Mínimo 3 caracteres" : string.Empty, esHttp ? string.Empty : conexion?.NombreUsuario);
        txtContrasena = Texto(conexion == null ? "Mínimo 4 caracteres" : "Déjala vacía para conservarla");
        txtContrasena.PasswordChar = '•';
        cmbQos = Opciones(new (string, object?)[] { ("0", 0), ("1", 1), ("2", 2) }, extras.Qos);
        swTls = new ToggleSwitch { IsChecked = extras.Tls, OnContent = string.Empty, OffContent = string.Empty, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        swTls.IsCheckedChanged += (_, _) =>
        {
            if (swTls.IsChecked == true && txtPuerto.Text?.Trim() == "1883") txtPuerto.Text = "8883";
            else if (swTls.IsChecked != true && txtPuerto.Text?.Trim() == "8883") txtPuerto.Text = "1883";
        };
        txtSuscripcion = Texto("agrosoft/sensores/#", esHttp ? "agrosoft/sensores/#" : string.IsNullOrWhiteSpace(conexion?.PrefijoTema) ? "agrosoft/sensores/#" : conexion!.PrefijoTema);
        txtPublicacion = Texto("agrosoft/comandos", extras.TopicoPublicacion);

        txtUrl = Texto("https://api.agrosoft.co/sensores", esHttp ? conexion!.Agente : string.Empty);
        cmbMetodo = Opciones(new (string, object?)[] { ("GET", "GET"), ("POST", "POST") }, extras.Metodo);
        cmbAutenticacion = Opciones(new (string, object?)[] { ("Ninguna", "Ninguna"), ("Básica", "Básica"), ("Token Bearer", "Bearer") }, extras.Autenticacion);
        txtIntervalo = Texto("60", extras.Intervalo.ToString());
        cmbFormato = Opciones(new (string, object?)[] { ("JSON", "JSON"), ("CSV", "CSV"), ("XML", "XML") }, extras.Formato);
        txtHttpUsuario = Texto("Usuario", esHttp && extras.Autenticacion == "Básica" ? conexion?.NombreUsuario : string.Empty);
        txtHttpClave = Texto(conexion == null ? "Mínimo 4 caracteres" : "Déjala vacía para conservarla");
        txtHttpClave.PasswordChar = '•';
        campoHttpUsuario = Campo("Usuario", txtHttpUsuario);
        campoHttpClave = Campo("Contraseña o token", txtHttpClave);

        Cuerpo.Children.Add(DosColumnas(Campo("Nombre de la conexión", txtNombre), Campo("Protocolo", cmbProtocolo)));

        var brokerPuerto = new Grid { ColumnDefinitions = new ColumnDefinitions("*,12,130") };
        brokerPuerto.Children.Add(Campo("Broker", txtBroker));
        var campoPuerto = Campo("Puerto", txtPuerto);
        Grid.SetColumn(campoPuerto, 2);
        brokerPuerto.Children.Add(campoPuerto);
        bloqueMqtt.Children.Add(brokerPuerto);
        bloqueMqtt.Children.Add(Campo("Client ID", txtClientId));
        bloqueMqtt.Children.Add(DosColumnas(Campo("Usuario", txtUsuario), Campo("Contraseña", txtContrasena)));

        var tls = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        tls.Children.Add(UiDron.T("Usar TLS/SSL", 14, UiDron.Texto, FontWeight.SemiBold, false));
        Grid.SetColumn(swTls, 1);
        tls.Children.Add(swTls);
        var cajaTls = new Border { Background = UiDron.C(UiDron.MutedFondo), CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 4), Child = tls, VerticalAlignment = VerticalAlignment.Bottom, MinHeight = 40 };
        bloqueMqtt.Children.Add(DosColumnas(Campo("QoS", cmbQos), cajaTls));
        bloqueMqtt.Children.Add(Campo("Tópico de suscripción", txtSuscripcion));
        bloqueMqtt.Children.Add(Campo("Tópico de publicación", txtPublicacion));

        bloqueHttp.Children.Add(Campo("URL del endpoint", txtUrl));
        bloqueHttp.Children.Add(DosColumnas(Campo("Método", cmbMetodo), Campo("Autenticación", cmbAutenticacion)));
        bloqueHttp.Children.Add(DosColumnas(campoHttpUsuario, campoHttpClave));
        bloqueHttp.Children.Add(DosColumnas(Campo("Intervalo de consulta (segundos)", txtIntervalo), Campo("Formato", cmbFormato)));

        Cuerpo.Children.Add(bloqueMqtt);
        Cuerpo.Children.Add(bloqueHttp);

        var vinculados = new HashSet<int>(extras.Sensores ?? (conexion == null
            ? new List<int>()
            : sensores.Where(s => s.GlobalConfigId == conexion.Id).Select(s => s.Id).ToList()));
        var rejilla = new List<Control>();
        foreach (var s in sensores.OrderBy(s => s.Medida).ThenBy(s => s.Nombre, StringComparer.OrdinalIgnoreCase))
        {
            var casilla = new CheckBox
            {
                Content = UiDron.T(s.Nombre, 13, UiDron.Texto, FontWeight.SemiBold, false),
                IsChecked = vinculados.Contains(s.Id),
            };
            casillas.Add((casilla, s.Id));
            rejilla.Add(casilla);
        }
        Control contenidoSensores = rejilla.Count == 0
            ? UiDron.T("Aún no hay sensores registrados.", 13, UiDron.Muted)
            : UiDron.Rejilla(3, 4, rejilla);
        Cuerpo.Children.Add(Campo("Vincular sensores", new Border
        {
            Background = UiDron.C("#F4F8F3"),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 8),
            Child = contenidoSensores,
        }));

        Cuerpo.Children.Add(resultado);

        btnProbar = UiDron.Btn("Probar conexión", "ghost", IcoConexion.PlayCirculo, clic: () => _ = ProbarAsync());
        btnGuardar = UiDron.Btn("Guardar conexión", "primary", Ico.CheckCirculo, clic: () => _ = GuardarAsync());
        btnProbar.HorizontalAlignment = HorizontalAlignment.Stretch;
        btnGuardar.HorizontalAlignment = HorizontalAlignment.Stretch;
        var acciones = DosColumnas(btnProbar, btnGuardar);
        acciones.Margin = new Thickness(0, 4, 0, 0);
        Cuerpo.Children.Add(acciones);

        cmbProtocolo.SelectionChanged += (_, _) => Actualizar();
        cmbAutenticacion.SelectionChanged += (_, _) => Actualizar();
        Actualizar();
    }

    private bool EsHttp => Valor(cmbProtocolo) as string == "HTTP";

    private string Autenticacion => Valor(cmbAutenticacion) as string ?? "Ninguna";

    private void Actualizar()
    {
        bloqueMqtt.IsVisible = !EsHttp;
        bloqueHttp.IsVisible = EsHttp;
        campoHttpUsuario.IsVisible = Autenticacion == "Básica";
        campoHttpClave.IsVisible = Autenticacion != "Ninguna";
        ((TextBlock)((StackPanel)campoHttpClave.Children[0]).Children[0]).Text = Autenticacion == "Bearer" ? "Token" : "Contraseña";
        resultado.IsVisible = false;
    }

    private void MostrarResultado(ResultadoPrueba r)
    {
        var color = r.Ok ? "#15803D" : "#B91C1C";
        resultado.Background = UiDron.C(r.Ok ? "#ECFDF5" : "#FEF2F2");
        resultado.Child = UiDron.Fila(8, UiDron.I(r.Ok ? Ico.CheckCirculo : Ico.XCirculo, color, 16), UiDron.T(r.Mensaje, 14, color, FontWeight.SemiBold));
        resultado.IsVisible = true;
    }

    private async Task ProbarAsync()
    {
        if (ocupado) return;
        ocupado = true;
        btnProbar.IsEnabled = false;
        TextoBoton(btnProbar, "Probando...");
        var r = EsHttp
            ? await ConexionesService.ProbarHttpAsync(txtUrl.Text ?? string.Empty, Valor(cmbMetodo) as string ?? "GET")
            : await ConexionesService.ProbarMqttAsync(txtBroker.Text ?? string.Empty, int.TryParse(txtPuerto.Text?.Trim(), out var p) ? p : 0);
        MostrarResultado(r);
        TextoBoton(btnProbar, "Probar conexión");
        btnProbar.IsEnabled = true;
        ocupado = false;
    }

    private async Task GuardarAsync()
    {
        if (ocupado) return;
        MostrarError(null);

        var nombre = txtNombre.Text?.Trim() ?? string.Empty;
        if (nombre.Length < 2) { MostrarError("Escribe el nombre de la conexión (mínimo 2 caracteres)."); return; }

        string agente;
        int puerto;
        string usuario;
        string clave;
        string prefijo;

        if (EsHttp)
        {
            var url = txtUrl.Text?.Trim() ?? string.Empty;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                MostrarError("Escribe una URL válida que empiece por http:// o https://.");
                return;
            }
            if (!int.TryParse(txtIntervalo.Text?.Trim(), out var intervalo) || intervalo < 5) { MostrarError("El intervalo debe ser un número de al menos 5 segundos."); return; }
            agente = url;
            puerto = uri.Port;
            prefijo = string.Empty;
            usuario = Autenticacion switch
            {
                "Básica" => txtHttpUsuario.Text?.Trim() ?? string.Empty,
                "Bearer" => "token-bearer",
                _ => "sin-autenticacion",
            };
            clave = Autenticacion == "Ninguna" ? "sin-clave" : txtHttpClave.Text ?? string.Empty;
            extras.Metodo = Valor(cmbMetodo) as string ?? "GET";
            extras.Autenticacion = Autenticacion;
            extras.Intervalo = intervalo;
            extras.Formato = Valor(cmbFormato) as string ?? "JSON";
        }
        else
        {
            agente = txtBroker.Text?.Trim() ?? string.Empty;
            if (agente.Length == 0) { MostrarError("Escribe el broker."); return; }
            if (!int.TryParse(txtPuerto.Text?.Trim(), out puerto) || puerto < 1 || puerto > 65535) { MostrarError("El puerto debe estar entre 1 y 65535."); return; }
            usuario = txtUsuario.Text?.Trim() ?? string.Empty;
            clave = txtContrasena.Text ?? string.Empty;
            prefijo = txtSuscripcion.Text?.Trim() ?? string.Empty;
            if (prefijo.Length == 0) { MostrarError("Escribe el tópico de suscripción."); return; }
            extras.ClientId = txtClientId.Text?.Trim() ?? string.Empty;
            extras.Qos = Valor(cmbQos) as int? ?? 1;
            extras.Tls = swTls.IsChecked == true;
            extras.TopicoPublicacion = txtPublicacion.Text?.Trim() ?? string.Empty;
        }

        var cambiaClave = conexion == null || clave.Length > 0 || (EsHttp && Autenticacion == "Ninguna");
        if (usuario.Length < 3) { MostrarError("El usuario debe tener al menos 3 caracteres."); return; }
        if (cambiaClave && clave.Length < 4) { MostrarError("La contraseña debe tener al menos 4 caracteres."); return; }

        ocupado = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Guardando...");

        var protocolo = EsHttp ? (agente.StartsWith("https", StringComparison.OrdinalIgnoreCase) ? "HTTPS" : "HTTP") : extras.Tls ? "MQTTS" : "MQTT";
        RespuestaApi<ConexionIot> r;
        if (conexion == null)
        {
            r = await ConexionesService.CrearConexionAsync(new
            {
                nombre,
                agente,
                puerto,
                protocolo,
                nombreUsuario = usuario,
                contrasena = clave,
                prefijoTema = prefijo,
                temasPredeterminados = EsHttp ? null : extras.TopicoPublicacion,
            });
        }
        else
        {
            var datos = new Dictionary<string, object?>
            {
                ["nombre"] = nombre,
                ["agente"] = agente,
                ["puerto"] = puerto,
                ["protocolo"] = protocolo,
                ["nombreUsuario"] = usuario,
                ["prefijoTema"] = prefijo,
            };
            if (cambiaClave) datos["contrasena"] = clave;
            r = await ConexionesService.ActualizarConexionAsync(conexion.Id, datos);
        }

        ocupado = false;
        btnGuardar.IsEnabled = true;
        TextoBoton(btnGuardar, "Guardar conexión");

        if (!r.Ok)
        {
            MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo guardar la conexión." : r.Mensaje);
            return;
        }

        var id = r.Dato?.Id ?? conexion?.Id ?? 0;
        if (id > 0)
        {
            extras.Sensores = casillas.Where(c => c.Casilla.IsChecked == true).Select(c => c.Id).ToList();
            ConexionesLocal.GuardarExtras(id, extras);
        }
        Close(true);
    }
}
