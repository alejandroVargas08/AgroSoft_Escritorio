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
    /// <summary>Si el usuario escribió el puerto a mano: entonces el interruptor TLS ya no lo cambia.</summary>
    private bool puertoTocado;
    private bool cambiandoPuerto;

    public ConexionFormWindow(ConexionIot? conexion, List<SensorIot> sensores) : base(conexion == null ? "Nueva conexión" : "Editar conexión")
    {
        this.conexion = conexion;
        extras = conexion == null ? new ExtrasConexion() : ConexionesLocal.Extras(conexion.Id);
        Width = 560;

        var esHttp = conexion?.EsHttp == true;
        // Conexión MQTT ya guardada: se cargan sus valores. Nueva (o HTTP): se precarga con el .env.
        var mqttGuardada = conexion != null && !esHttp;
        var env = ConexionEnVivo.DelEnv();
        var hostEnv = env.Host;
        var puertoEnv = env.EstaConfigurado ? env.Puerto : ConexionEnVivo.PuertoTls;
        var tlsEnv = puertoEnv != ConexionEnVivo.PuertoSinTls;
        var topicoEnv = env.TopicoSuscripcion;

        txtNombre = Texto("Ej. Broker principal", conexion?.Nombre ?? (conexion == null ? "Estación EMQX Cloud" : null));
        cmbProtocolo = Opciones(new (string, object?)[] { ("MQTT", "MQTT"), ("HTTP", "HTTP") }, esHttp ? "HTTP" : "MQTT");

        txtBroker = Texto("tu-broker.emqxsl.com", mqttGuardada ? conexion!.Agente : hostEnv);
        txtPuerto = Texto(ConexionEnVivo.PuertoTls.ToString(), (mqttGuardada ? conexion!.Puerto : puertoEnv).ToString());
        txtClientId = Texto("agrosoft-app-…", mqttGuardada && !string.IsNullOrWhiteSpace(extras.ClientId) ? extras.ClientId : ConexionEnVivo.ClientIdPorDefecto);
        txtUsuario = Texto(conexion == null ? "Mínimo 3 caracteres" : string.Empty, mqttGuardada ? conexion!.NombreUsuario : esHttp ? string.Empty : env.Usuario);
        txtContrasena = Texto(conexion == null ? "Mínimo 4 caracteres" : "Déjala vacía para conservarla");
        txtContrasena.PasswordChar = '•';
        // Nueva conexión: la contraseña del .env va precargada, pero oculta. Nunca se escribe en el código ni en logs.
        if (conexion == null) txtContrasena.Text = ConexionEnVivo.Contrasena(null, hostEnv, env.Usuario) ?? string.Empty;
        cmbQos = Opciones(new (string, object?)[] { ("0", 0), ("1", 1), ("2", 2) }, mqttGuardada ? extras.Qos : 1);
        var tlsInicial = mqttGuardada
            ? extras.Tls || string.Equals(conexion!.Protocolo, "MQTTS", StringComparison.OrdinalIgnoreCase)
            : tlsEnv;
        swTls = new ToggleSwitch { IsChecked = tlsInicial, OnContent = string.Empty, OffContent = string.Empty, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        txtPuerto.TextChanged += (_, _) =>
        {
            if (!cambiandoPuerto) puertoTocado = true;
        };
        swTls.IsCheckedChanged += (_, _) =>
        {
            // TLS: 8883, sin TLS: 1883, salvo que el usuario haya escrito otro puerto a mano.
            var actual = txtPuerto.Text?.Trim();
            var esEstandar = actual == ConexionEnVivo.PuertoTls.ToString() || actual == ConexionEnVivo.PuertoSinTls.ToString() || string.IsNullOrEmpty(actual);
            if (puertoTocado && !esEstandar) return;
            cambiandoPuerto = true;
            txtPuerto.Text = (swTls.IsChecked == true ? ConexionEnVivo.PuertoTls : ConexionEnVivo.PuertoSinTls).ToString();
            cambiandoPuerto = false;
            puertoTocado = false;
        };
        var suscripcion = mqttGuardada && !string.IsNullOrWhiteSpace(conexion!.PrefijoTema) ? conexion.PrefijoTema!.Trim() : topicoEnv;
        txtSuscripcion = Texto(ConfigMqtt.TopicoPorDefecto, suscripcion);
        txtPublicacion = Texto(ConexionEnVivo.TopicoComandos(ConfigMqtt.TopicoPorDefecto),
            mqttGuardada && !string.IsNullOrWhiteSpace(extras.TopicoPublicacion) ? extras.TopicoPublicacion : ConexionEnVivo.TopicoComandos(suscripcion));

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
        bloqueMqtt.Children.Add(ConAyuda(Campo("Tópico de suscripción", txtSuscripcion), "La app escucha aquí los datos que envía el ESP32."));
        bloqueMqtt.Children.Add(ConAyuda(Campo("Tópico de publicación", txtPublicacion), "La app envía aquí comandos al ESP32 (opcional)."));

        bloqueHttp.Children.Add(Campo("URL del endpoint", txtUrl));
        bloqueHttp.Children.Add(DosColumnas(Campo("Método", cmbMetodo), Campo("Autenticación", cmbAutenticacion)));
        bloqueHttp.Children.Add(DosColumnas(campoHttpUsuario, campoHttpClave));
        bloqueHttp.Children.Add(DosColumnas(Campo("Intervalo de consulta (segundos)", txtIntervalo), Campo("Formato", cmbFormato)));

        Cuerpo.Children.Add(bloqueMqtt);
        Cuerpo.Children.Add(bloqueHttp);

        // Nueva conexión: se marcan los sensores de la estación (humedad del aire, humedad del suelo, temperatura y UV).
        var vinculados = new HashSet<int>(extras.Sensores ?? (conexion == null
            ? sensores.Where(EsSensorDeEstacion).Select(s => s.Id).ToList()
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

    /// <summary>Medidas que llegan en el payload del ESP32 (temperatura, humedad, suelo, uv).</summary>
    private static readonly HashSet<string> MedidasEstacion = new() { "temperatura", "humedad", "humedad_suelo", "uv" };

    private static bool EsSensorDeEstacion(SensorIot s) =>
        s.Activo && MedidasEstacion.Contains(s.Medida) && !(s.Protocolo ?? "MQTT").StartsWith("HTTP", StringComparison.OrdinalIgnoreCase);

    private static StackPanel ConAyuda(StackPanel campo, string ayuda)
    {
        campo.Children.Add(UiDron.T(ayuda, 12, UiDron.Muted));
        return campo;
    }

    private int Puerto => int.TryParse(txtPuerto.Text?.Trim(), out var p) ? p : 0;

    /// <summary>Lo que hay escrito en el bloque MQTT del formulario (sin la contraseña).</summary>
    private ParametrosMqtt ParametrosFormulario() => new(
        ConexionesService.Host(txtBroker.Text ?? string.Empty),
        Puerto,
        swTls.IsChecked == true,
        txtUsuario.Text?.Trim(),
        txtSuscripcion.Text?.Trim() ?? string.Empty,
        string.IsNullOrWhiteSpace(txtClientId.Text) ? ConexionEnVivo.ClientIdPorDefecto : txtClientId.Text.Trim(),
        Valor(cmbQos) as int? ?? 1,
        conexion?.Id);

    /// <summary>La contraseña escrita o, si se dejó vacía al editar, la conocida para ese broker y usuario.</summary>
    private string? ContrasenaFormulario(ParametrosMqtt p) =>
        !string.IsNullOrEmpty(txtContrasena.Text) ? txtContrasena.Text : ConexionEnVivo.Contrasena(p);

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
        resultado.IsVisible = false;
        ResultadoPrueba r;
        if (EsHttp)
        {
            r = await ConexionesService.ProbarHttpAsync(txtUrl.Text ?? string.Empty, Valor(cmbMetodo) as string ?? "GET");
        }
        else
        {
            var p = ParametrosFormulario();
            r = await ConexionesService.ProbarMqttAsync(p, ContrasenaFormulario(p));
        }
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
            if (extras.ClientId.Length == 0) extras.ClientId = ConexionEnVivo.ClientIdPorDefecto;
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

            // La última conexión MQTT guardada es la que usa la tarjeta "Estación en vivo".
            if (!EsHttp)
            {
                ConexionEnVivo.Usar(new ConexionMqttGuardada
                {
                    Id = id,
                    Host = ConexionesService.Host(agente),
                    Puerto = puerto,
                    Tls = extras.Tls,
                    Usuario = usuario,
                    TopicoSuscripcion = prefijo,
                    ClientId = extras.ClientId,
                    Qos = extras.Qos,
                }, clave.Length > 0 ? clave : null);
            }
        }
        Close(true);
    }
}
