using System;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;

namespace AgroSoft.Escritorio.Mqtt
{
    /// <summary>
    /// "Probar conexión": conecta de verdad con MQTTnet (TLS y credenciales incluidos), se suscribe al tópico
    /// y espera unos segundos por si llega un mensaje. Usa un cliente aparte, con un Client ID propio,
    /// para no expulsar a la conexión en vivo de la app.
    /// </summary>
    public static class PruebaMqtt
    {
        private static readonly TimeSpan EsperaMensaje = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan EsperaConexion = TimeSpan.FromSeconds(12);

        public static async Task<ResultadoPrueba> EjecutarAsync(ParametrosMqtt p, string? contrasena)
        {
            var host = ConexionesService.Host(p.Host);
            if (host.Length == 0) return new ResultadoPrueba(false, 0, "Escribe el broker.");
            if (p.Puerto is < 1 or > 65535) return new ResultadoPrueba(false, 0, "El puerto debe estar entre 1 y 65535.");
            if (string.IsNullOrWhiteSpace(p.TopicoSuscripcion)) return new ResultadoPrueba(false, 0, "Escribe el tópico de suscripción.");
            if (!string.IsNullOrEmpty(p.Usuario) && string.IsNullOrEmpty(contrasena))
                return new ResultadoPrueba(false, 0, "Escribe la contraseña para probar la conexión.");
            p = p with { Host = host, TopicoSuscripcion = p.TopicoSuscripcion.Trim() };

            var clientId = $"{p.ClientId}-prueba-{ConexionEnVivo.Aleatorio(4)}";
            var qos = (MqttQualityOfServiceLevel)Math.Clamp(p.Qos, 0, 2);
            using var cliente = new MqttFactory().CreateMqttClient();

            var recibido = new TaskCompletionSource<(string Topico, string Payload)>(TaskCreationOptions.RunContinuationsAsynchronously);
            cliente.ApplicationMessageReceivedAsync += e =>
            {
                var topico = e.ApplicationMessage.Topic;
                var payload = Encoding.UTF8.GetString(e.ApplicationMessage.PayloadSegment);
                MqttDiag.Log($"[Prueba] Mensaje recibido. Tópico='{topico}' Payload={payload}");
                recibido.TrySetResult((topico, payload));
                return Task.CompletedTask;
            };

            MqttDiag.Log($"[Prueba] Conectando a {p} · client id '{clientId}'");
            var reloj = Stopwatch.StartNew();
            try
            {
                using var cts = new CancellationTokenSource(EsperaConexion);
                var r = await cliente.ConnectAsync(MqttService.CrearOpciones(p, contrasena, clientId), cts.Token);
                if (r.ResultCode != MqttClientConnectResultCode.Success)
                    throw new MQTTnet.Adapter.MqttConnectingFailedException($"Conexión rechazada: {r.ResultCode}", null, r);
            }
            catch (Exception ex)
            {
                var mensaje = MqttService.DescribirError(ex, p);
                MqttDiag.Error($"[Prueba] {mensaje} [{ex.GetType().Name}]");
                return new ResultadoPrueba(false, reloj.ElapsedMilliseconds, mensaje);
            }
            var ms = reloj.ElapsedMilliseconds;
            MqttDiag.Log($"[Prueba] Conectado en {ms} ms");

            try
            {
                var sub = await cliente.SubscribeAsync(p.TopicoSuscripcion, qos);
                var codigo = sub.Items.FirstOrDefault()?.ResultCode;
                MqttDiag.Log($"[Prueba] Suscrito a '{p.TopicoSuscripcion}' (QoS {(int)qos}) → {codigo}");
                if (codigo is not (MqttClientSubscribeResultCode.GrantedQoS0 or MqttClientSubscribeResultCode.GrantedQoS1 or MqttClientSubscribeResultCode.GrantedQoS2))
                    return new ResultadoPrueba(false, ms,
                        $"Conectado, pero el broker rechazó la suscripción a «{p.TopicoSuscripcion}» ({codigo}). Revisa los permisos (ACL) del usuario en el broker.");

                var llego = await Task.WhenAny(recibido.Task, Task.Delay(EsperaMensaje)) == recibido.Task;
                var detalle = llego
                    ? $"Mensaje recibido en «{recibido.Task.Result.Topico}»: {Recortar(recibido.Task.Result.Payload, 160)}"
                    : $"No llegó ningún mensaje en {EsperaMensaje.TotalSeconds:0} s. ¿El ESP32 está encendido y publicando en este tópico?";
                if (!llego) MqttDiag.Log($"[Prueba] Sin mensajes en {EsperaMensaje.TotalSeconds:0} s");
                return new ResultadoPrueba(true, ms, $"Conectado · {ms} ms · suscrito a «{p.TopicoSuscripcion}».\n{detalle}");
            }
            catch (Exception ex)
            {
                MqttDiag.Error($"[Prueba] Error tras conectar: {ex.Message}");
                return new ResultadoPrueba(false, ms, $"Conectado, pero falló la suscripción a «{p.TopicoSuscripcion}»: {ex.GetBaseException().Message}");
            }
            finally
            {
                try
                {
                    if (cliente.IsConnected) await cliente.DisconnectAsync();
                }
                catch (Exception) { }
            }
        }

        private static string Recortar(string texto, int max) => texto.Length <= max ? texto : texto[..max] + "…";
    }
}
