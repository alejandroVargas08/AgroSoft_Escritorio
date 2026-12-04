using System;
using AgroSoft.Escritorio.Api;

namespace AgroSoft.Escritorio.Mqtt
{
    /// <summary>
    /// Datos del broker MQTT leídos del archivo .env (HOST_MQTT, PORT_MQTT, USER_MQTT, PASS_MQTT).
    /// Una variable de entorno con el mismo nombre tiene prioridad sobre el archivo.
    /// </summary>
    public sealed class ConfigMqtt
    {
        public string Host { get; init; } = string.Empty;
        public int Puerto { get; init; } = 8883;
        public string? Usuario { get; init; }
        public string? Contrasena { get; init; }

        /// <summary>Tópico donde publica la estación Arduino (TOPIC_MQTT en el .env).</summary>
        public string TopicoTelemetria { get; init; } = TopicoPorDefecto;

        public const string TopicoPorDefecto = "agrosoft/janier-7f3k/telemetria";

        /// <summary>El puerto 8883 es MQTT sobre TLS (obligatorio en EMQX Cloud).</summary>
        public bool UsaTls => Puerto == 8883 || Puerto == 8084;

        public bool EstaConfigurado => Host.Length > 0 && Puerto is > 0 and <= 65535;

        private static ConfigMqtt? actual;

        public static ConfigMqtt Actual => actual ??= Cargar();

        public static ConfigMqtt Cargar()
        {
            var puertoTexto = Leer("PORT_MQTT");
            return new ConfigMqtt
            {
                Host = Leer("HOST_MQTT")?.Trim() ?? string.Empty,
                Puerto = int.TryParse(puertoTexto, out var p) ? p : 8883,
                Usuario = Leer("USER_MQTT"),
                Contrasena = Leer("PASS_MQTT"),
                TopicoTelemetria = Leer("TOPIC_MQTT")?.Trim() is { Length: > 0 } t ? t : TopicoPorDefecto,
            };
        }

        /// <summary>Vuelve a leer el .env (por ejemplo, si se editó con la app abierta).</summary>
        public static void Recargar() => actual = Cargar();

        private static string? Leer(string clave)
        {
            var deEntorno = Environment.GetEnvironmentVariable(clave);
            return string.IsNullOrWhiteSpace(deEntorno) ? Preferencias.LeerDeEnv(clave) : deEntorno;
        }

        public override string ToString() => $"{(UsaTls ? "mqtts" : "mqtt")}://{Host}:{Puerto} (usuario: {Usuario ?? "—"})";
    }
}
