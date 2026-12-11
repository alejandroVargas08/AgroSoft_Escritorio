using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MQTTnet;
using MQTTnet.Adapter;
using MQTTnet.Client;
using MQTTnet.Protocol;

namespace AgroSoft.Escritorio.Mqtt
{
    /// <summary>
    /// Cliente MQTT único de la aplicación. Se conecta con la conexión que indica <see cref="ConexionEnVivo.Actual"/>
    /// (la última guardada en "Conexiones" o, si no hay, la del .env).
    /// Reintenta la conexión cada 5 s si se cae y vuelve a suscribir los tópicos.
    /// </summary>
    public sealed class MqttService
    {
        public static MqttService Instancia { get; } = new();

        private readonly IMqttClient cliente = new MqttFactory().CreateMqttClient();
        private readonly HashSet<string> topicos = new();
        private readonly SemaphoreSlim candado = new(1, 1);
        private MqttClientOptions? opciones;
        private ParametrosMqtt? parametros;
        private bool desconexionManual;
        private int reconectando;

        /// <summary>Se dispara con (tópico, payload en texto) por cada mensaje recibido.</summary>
        public event Action<string, string>? MensajeRecibido;
        public event Action<string>? EstadoCambiado;

        public bool EstaConectado => cliente.IsConnected;

        private MqttService()
        {
            cliente.ConnectedAsync += async _ =>
            {
                MqttDiag.Log($"Conectado a {parametros}");
                EstadoCambiado?.Invoke("Conectado");
                string[] lista;
                lock (topicos)
                {
                    lista = new string[topicos.Count];
                    topicos.CopyTo(lista);
                }
                foreach (var t in lista)
                    await SuscribirEnBrokerAsync(t);
            };

            cliente.DisconnectedAsync += e =>
            {
                MqttDiag.Log($"Desconectado. Motivo: {e.Reason} {e.ReasonString} {e.Exception?.Message}");
                EstadoCambiado?.Invoke("Desconectado");
                if (!desconexionManual && Interlocked.Exchange(ref reconectando, 1) == 0)
                    _ = Task.Run(ReconectarAsync);
                return Task.CompletedTask;
            };

            cliente.ApplicationMessageReceivedAsync += e =>
            {
                var topico = e.ApplicationMessage.Topic;
                var payload = Encoding.UTF8.GetString(e.ApplicationMessage.PayloadSegment);
                MqttDiag.Log($"Mensaje recibido. Tópico='{topico}' Payload={payload}");
                try
                {
                    MensajeRecibido?.Invoke(topico, payload);
                }
                catch (Exception ex)
                {
                    // Un error en un suscriptor no debe cortar la recepción de los siguientes mensajes.
                    MqttDiag.Error($"Al procesar el mensaje de '{topico}': {ex}");
                }
                return Task.CompletedTask;
            };
        }

        /// <summary>
        /// Opciones de MQTTnet compartidas por la conexión en vivo y por "Probar conexión".
        /// La contraseña solo se pasa a MQTTnet; no se escribe en ningún log.
        /// </summary>
        internal static MqttClientOptions CrearOpciones(ParametrosMqtt p, string? contrasena, string clientId)
        {
            var builder = new MqttClientOptionsBuilder()
                .WithTcpServer(p.Host, p.Puerto)
                .WithClientId(clientId)
                .WithCleanSession()
                .WithKeepAlivePeriod(TimeSpan.FromSeconds(30))
                .WithTimeout(TimeSpan.FromSeconds(10));

            if (!string.IsNullOrEmpty(p.Usuario))
                builder.WithCredentials(p.Usuario, contrasena ?? string.Empty);

            if (p.Tls)
                builder.WithTlsOptions(o => o
                    .UseTls()
                    .WithSslProtocols(SslProtocols.Tls12 | SslProtocols.Tls13)
                    // La consulta CRL/OCSP se queda colgada en algunas redes y cancela el CONNECT.
                    // El certificado del broker se sigue validando (cadena y nombre de host).
                    .WithRevocationMode(X509RevocationMode.NoCheck));

            return builder.Build();
        }

        /// <summary>Traduce la excepción de MQTTnet a un mensaje claro para el usuario.</summary>
        internal static string DescribirError(Exception ex, ParametrosMqtt p)
        {
            if (ex is MqttConnectingFailedException fallo)
            {
                return fallo.ResultCode switch
                {
                    MqttClientConnectResultCode.BadUserNameOrPassword or MqttClientConnectResultCode.NotAuthorized =>
                        $"Error de credenciales: el broker rechazó el usuario «{p.Usuario}» o la contraseña ({fallo.ResultCode}).",
                    MqttClientConnectResultCode.ClientIdentifierNotValid =>
                        $"El broker rechazó el Client ID «{p.ClientId}». Prueba con otro.",
                    _ => $"El broker rechazó la conexión ({fallo.ResultCode}).",
                };
            }

            // MQTTnet envuelve los errores de red/TLS: se busca la causa real.
            for (var e = ex; e != null; e = e.InnerException)
            {
                switch (e)
                {
                    case AuthenticationException:
                        return $"Fallo en TLS con {p.Host}:{p.Puerto}: {e.Message}" +
                               (p.Puerto == ConexionEnVivo.PuertoSinTls ? " (el puerto 1883 no usa TLS: prueba 8883)." : string.Empty);
                    case SocketException s when s.SocketErrorCode == SocketError.HostNotFound || s.SocketErrorCode == SocketError.NoData:
                        return $"No se encontró el broker «{p.Host}». Revisa el nombre del host o tu conexión a internet.";
                    case SocketException s when s.SocketErrorCode == SocketError.ConnectionRefused:
                        return $"{p.Host} rechazó la conexión en el puerto {p.Puerto}. Revisa el puerto.";
                    case SocketException s when s.SocketErrorCode == SocketError.TimedOut:
                        return $"Sin respuesta de {p.Host}:{p.Puerto} (tiempo agotado). Revisa el puerto o el firewall.";
                    case OperationCanceledException:
                        return $"Sin respuesta de {p.Host}:{p.Puerto} (tiempo agotado). Revisa el puerto, TLS o el firewall." +
                               (p.Tls ? string.Empty : " EMQX Cloud exige TLS en el puerto 8883.");
                }
            }
            var raiz = ex.GetBaseException();
            return $"No se pudo conectar a {p.Host}:{p.Puerto}. {raiz.Message}";
        }

        /// <summary>Conecta con la conexión en vivo. Devuelve null si todo salió bien o el mensaje de error.</summary>
        public async Task<string?> ConectarAsync(CancellationToken ct = default)
        {
            if (cliente.IsConnected) return null;

            var p = ConexionEnVivo.Actual;
            if (!p.EstaConfigurado)
                return "No hay broker MQTT configurado. Guarda una conexión MQTT en Conexiones o define HOST_MQTT y PORT_MQTT en el archivo .env.";
            var contrasena = ConexionEnVivo.Contrasena(p);
            if (!string.IsNullOrEmpty(p.Usuario) && string.IsNullOrEmpty(contrasena))
                return p.ConexionId == null
                    ? "Falta PASS_MQTT en el archivo .env (contraseña del usuario MQTT)."
                    : $"Falta la contraseña del usuario «{p.Usuario}». Edita la conexión y vuelve a escribirla (o usa el usuario del .env).";

            // Sufijo por proceso: dos instancias de la app con el mismo Client ID se expulsarían entre sí.
            var clientId = $"{p.ClientId}-{ConexionEnVivo.Aleatorio(4)}";
            MqttDiag.Log($"Conectando a {p} · client id '{clientId}' · tópico de suscripción: '{p.TopicoSuscripcion}'");

            desconexionManual = false;

            // Varias pantallas pueden pedir la conexión a la vez; solo una intenta conectar.
            await candado.WaitAsync(ct);
            try
            {
                if (cliente.IsConnected) return null;
                parametros = p;
                opciones = CrearOpciones(p, contrasena, clientId);
                await cliente.ConnectAsync(opciones, ct);
                return null;
            }
            catch (Exception ex)
            {
                var mensaje = DescribirError(ex, p);
                MqttDiag.Error($"{mensaje} [{ex.GetType().Name}]");
                EstadoCambiado?.Invoke($"Error: {mensaje}");
                return mensaje;
            }
            finally
            {
                candado.Release();
            }
        }

        /// <summary>
        /// Se llama después de guardar, eliminar o desactivar una conexión: si la conexión en vivo cambió,
        /// se desconecta, deja el tópico anterior y se conecta con la nueva.
        /// </summary>
        public async Task<string?> AplicarConexionEnVivoAsync()
        {
            var nueva = ConexionEnVivo.Actual;
            var anterior = parametros;
            if (cliente.IsConnected && anterior == nueva) return null;

            MqttDiag.Log($"Cambio de conexión en vivo: {anterior?.ToString() ?? "(ninguna)"} → {nueva}");
            if (anterior != null && anterior.TopicoSuscripcion != nueva.TopicoSuscripcion)
                lock (topicos) topicos.Remove(anterior.TopicoSuscripcion);
            if (nueva.TopicoSuscripcion.Length > 0)
                lock (topicos) topicos.Add(nueva.TopicoSuscripcion);

            await DesconectarAsync();
            return await ConectarAsync();
        }

        public async Task SuscribirAsync(string topico)
        {
            topico = topico.Trim();
            if (topico.Length == 0) return;
            bool nuevo;
            lock (topicos) nuevo = topicos.Add(topico);
            // Si ya estaba, ConnectedAsync o una llamada anterior ya lo suscribió: no se duplica.
            if (nuevo && cliente.IsConnected)
                await SuscribirEnBrokerAsync(topico);
        }

        private async Task SuscribirEnBrokerAsync(string topico)
        {
            var qos = (MqttQualityOfServiceLevel)Math.Clamp(parametros?.Qos ?? 1, 0, 2);
            try
            {
                var r = await cliente.SubscribeAsync(topico, qos);
                foreach (var item in r.Items)
                    MqttDiag.Log($"Suscrito a '{item.TopicFilter.Topic}' (QoS {(int)qos}) → {item.ResultCode}");
            }
            catch (Exception ex)
            {
                MqttDiag.Error($"No se pudo suscribir a '{topico}': {ex.Message}");
            }
        }

        public async Task DesuscribirAsync(string topico)
        {
            topico = topico.Trim();
            lock (topicos) topicos.Remove(topico);
            if (cliente.IsConnected)
                await cliente.UnsubscribeAsync(topico);
        }

        public Task PublicarAsync(string topico, string payload, bool retener = false) =>
            cliente.PublishAsync(new MqttApplicationMessageBuilder()
                .WithTopic(topico)
                .WithPayload(payload)
                .WithQualityOfServiceLevel((MqttQualityOfServiceLevel)Math.Clamp(parametros?.Qos ?? 1, 0, 2))
                .WithRetainFlag(retener)
                .Build());

        public async Task DesconectarAsync()
        {
            desconexionManual = true;
            await candado.WaitAsync();
            try
            {
                if (cliente.IsConnected) await cliente.DisconnectAsync();
            }
            catch (Exception ex)
            {
                MqttDiag.Error($"Al desconectar: {ex.Message}");
            }
            finally
            {
                candado.Release();
            }
        }

        private async Task ReconectarAsync()
        {
            try
            {
                while (!desconexionManual && !cliente.IsConnected && opciones != null)
                {
                    EstadoCambiado?.Invoke("Reconectando...");
                    await candado.WaitAsync();
                    try
                    {
                        if (!cliente.IsConnected && !desconexionManual) await cliente.ConnectAsync(opciones);
                    }
                    catch (Exception ex)
                    {
                        if (parametros != null) MqttDiag.Error($"Reintento fallido: {DescribirError(ex, parametros)}");
                    }
                    finally { candado.Release(); }
                    if (!cliente.IsConnected && !desconexionManual)
                        await Task.Delay(TimeSpan.FromSeconds(5));
                }
            }
            finally
            {
                Interlocked.Exchange(ref reconectando, 0);
            }
        }
    }
}
