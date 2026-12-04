using System;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;

namespace AgroSoft.Escritorio.Mqtt
{
    /// <summary>
    /// Cliente MQTT único de la aplicación, conectado al broker definido en el .env (ver <see cref="ConfigMqtt"/>).
    /// Reintenta la conexión cada 5 s si se cae y vuelve a suscribir los tópicos.
    /// </summary>
    public sealed class MqttService
    {
        public static MqttService Instancia { get; } = new();

        private readonly IMqttClient cliente = new MqttFactory().CreateMqttClient();
        private readonly System.Collections.Generic.HashSet<string> topicos = new();
        private readonly SemaphoreSlim candado = new(1, 1);
        private MqttClientOptions? opciones;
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
                EstadoCambiado?.Invoke("Conectado");
                string[] lista;
                lock (topicos) lista = new string[topicos.Count];
                lock (topicos) topicos.CopyTo(lista);
                foreach (var t in lista)
                    await cliente.SubscribeAsync(t, MqttQualityOfServiceLevel.AtLeastOnce);
            };

            cliente.DisconnectedAsync += e =>
            {
                EstadoCambiado?.Invoke("Desconectado");
                if (!desconexionManual && Interlocked.Exchange(ref reconectando, 1) == 0)
                    _ = Task.Run(ReconectarAsync);
                return Task.CompletedTask;
            };

            cliente.ApplicationMessageReceivedAsync += e =>
            {
                var payload = Encoding.UTF8.GetString(e.ApplicationMessage.PayloadSegment);
                MensajeRecibido?.Invoke(e.ApplicationMessage.Topic, payload);
                return Task.CompletedTask;
            };
        }

        /// <summary>Conecta al broker del .env. Devuelve null si todo salió bien o el mensaje de error.</summary>
        public async Task<string?> ConectarAsync(CancellationToken ct = default)
        {
            if (cliente.IsConnected) return null;

            var config = ConfigMqtt.Actual;
            if (!config.EstaConfigurado)
                return "No hay broker MQTT configurado. Define HOST_MQTT y PORT_MQTT en el archivo .env.";

            var builder = new MqttClientOptionsBuilder()
                .WithTcpServer(config.Host, config.Puerto)
                .WithClientId($"AgroSoft_Escritorio_{Guid.NewGuid():N}")
                .WithCleanSession()
                .WithKeepAlivePeriod(TimeSpan.FromSeconds(30))
                .WithTimeout(TimeSpan.FromSeconds(10));

            if (!string.IsNullOrEmpty(config.Usuario))
                builder.WithCredentials(config.Usuario, config.Contrasena);

            if (config.UsaTls)
                builder.WithTlsOptions(o => o
                    .UseTls()
                    .WithSslProtocols(SslProtocols.Tls12 | SslProtocols.Tls13)
                    // La consulta CRL/OCSP se queda colgada en algunas redes y cancela el CONNECT.
                    // El certificado del broker se sigue validando (cadena y nombre de host).
                    .WithRevocationMode(X509RevocationMode.NoCheck));

            desconexionManual = false;

            // Varias pantallas pueden pedir la conexión a la vez; solo una intenta conectar.
            await candado.WaitAsync(ct);
            try
            {
                if (cliente.IsConnected) return null;
                opciones = builder.Build();
                await cliente.ConnectAsync(opciones, ct);
                return null;
            }
            catch (Exception ex)
            {
                var mensaje = $"No se pudo conectar a {config.Host}:{config.Puerto}. {ex.Message}";
                EstadoCambiado?.Invoke($"Error: {ex.Message}");
                return mensaje;
            }
            finally
            {
                candado.Release();
            }
        }

        public async Task SuscribirAsync(string topico)
        {
            lock (topicos) topicos.Add(topico);
            if (cliente.IsConnected)
                await cliente.SubscribeAsync(topico, MqttQualityOfServiceLevel.AtLeastOnce);
        }

        public async Task DesuscribirAsync(string topico)
        {
            lock (topicos) topicos.Remove(topico);
            if (cliente.IsConnected)
                await cliente.UnsubscribeAsync(topico);
        }

        public Task PublicarAsync(string topico, string payload, bool retener = false) =>
            cliente.PublishAsync(new MqttApplicationMessageBuilder()
                .WithTopic(topico)
                .WithPayload(payload)
                .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                .WithRetainFlag(retener)
                .Build());

        public async Task DesconectarAsync()
        {
            desconexionManual = true;
            if (cliente.IsConnected) await cliente.DisconnectAsync();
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
                        if (!cliente.IsConnected) await cliente.ConnectAsync(opciones);
                    }
                    catch { }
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
