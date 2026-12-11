using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AgroSoft.Escritorio.Api;

namespace AgroSoft.Escritorio.Mqtt
{
    /// <summary>
    /// Datos de conexión a un broker MQTT. No incluye la contraseña a propósito: así nunca acaba en un log
    /// ni en un ToString (se obtiene aparte con <see cref="ConexionEnVivo.Contrasena"/>).
    /// </summary>
    public sealed record ParametrosMqtt(
        string Host,
        int Puerto,
        bool Tls,
        string? Usuario,
        string TopicoSuscripcion,
        string ClientId,
        int Qos,
        int? ConexionId)
    {
        public bool EstaConfigurado => Host.Length > 0 && Puerto is > 0 and <= 65535;

        public override string ToString() =>
            $"{(Tls ? "mqtts" : "mqtt")}://{Host}:{Puerto} (usuario: {(string.IsNullOrEmpty(Usuario) ? "—" : Usuario)}, QoS {Qos}, " +
            $"conexión: {(ConexionId is int id ? $"guardada #{id}" : ".env")})";
    }

    /// <summary>
    /// Decide con qué broker y tópico se conecta la tarjeta "Estación en vivo" (y el registro de lecturas):
    /// la última conexión MQTT guardada desde el formulario "Nueva/Editar conexión", o, si no hay ninguna
    /// (o está desactivada), los valores del archivo .env (<see cref="ConfigMqtt"/>).
    /// </summary>
    public static class ConexionEnVivo
    {
        public const int PuertoTls = 8883;
        public const int PuertoSinTls = 1883;

        /// <summary>Contraseñas escritas en el formulario durante esta sesión. Solo en memoria: nunca se guardan en disco.</summary>
        private static readonly Dictionary<int, string> clavesSesion = new();

        /// <summary>La conexión guardada que usa la tarjeta, o null si se usan los valores del .env.</summary>
        private static ConexionMqttGuardada? Guardada
        {
            get
            {
                var g = ConexionesLocal.Estado.EnVivo;
                if (g == null || string.IsNullOrWhiteSpace(g.Host)) return null;
                return ConexionesLocal.Extras(g.Id).Activo == false ? null : g;
            }
        }

        public static ParametrosMqtt Actual
        {
            get
            {
                if (Guardada is { } g)
                    return new ParametrosMqtt(g.Host.Trim(), g.Puerto, g.Tls, g.Usuario, g.TopicoSuscripcion.Trim(),
                        string.IsNullOrWhiteSpace(g.ClientId) ? ClientIdPorDefecto : g.ClientId.Trim(), Math.Clamp(g.Qos, 0, 2), g.Id);
                return DelEnv();
            }
        }

        /// <summary>Valores del .env, usados para precargar el formulario y cuando no hay conexión guardada.</summary>
        public static ParametrosMqtt DelEnv()
        {
            var env = ConfigMqtt.Actual;
            return new ParametrosMqtt(env.Host, env.Puerto, env.UsaTls, env.Usuario, env.TopicoTelemetria, ClientIdPorDefecto, 1, null);
        }

        /// <summary>Tópico de publicación sugerido: el mismo prefijo que el de suscripción terminado en "/comandos".</summary>
        public static string TopicoComandos(string topicoSuscripcion)
        {
            var t = topicoSuscripcion.Trim().TrimEnd('/', '#', '+').TrimEnd('/');
            var barra = t.LastIndexOf('/');
            return (barra > 0 ? t[..barra] : t.Length > 0 ? t : "agrosoft") + "/comandos";
        }

        private static string? clientIdPorDefecto;

        /// <summary>"agrosoft-app-&lt;equipo&gt;-&lt;aleatorio&gt;": distinto del ESP32 y de otras instancias de la app.</summary>
        public static string ClientIdPorDefecto => clientIdPorDefecto ??= $"agrosoft-app-{Equipo()}-{Aleatorio(4)}";

        /// <summary>Sufijo aleatorio corto para que dos clientes con el mismo Client ID no se desconecten entre sí.</summary>
        public static string Aleatorio(int caracteres) => Guid.NewGuid().ToString("N")[..caracteres];

        private static string Equipo()
        {
            var sb = new StringBuilder();
            foreach (var c in Environment.MachineName.ToLowerInvariant())
                if (char.IsAsciiLetterOrDigit(c) || c == '-') sb.Append(c);
            var texto = sb.ToString().Trim('-');
            return texto.Length == 0 ? "pc" : texto.Length > 20 ? texto[..20] : texto;
        }

        /// <summary>
        /// Contraseña para conectarse: la escrita en el formulario en esta sesión o, si el broker y el usuario
        /// coinciden con los del .env, PASS_MQTT. Devuelve null si no se conoce.
        /// </summary>
        public static string? Contrasena(int? conexionId, string host, string? usuario)
        {
            lock (clavesSesion)
                if (conexionId is int id && clavesSesion.TryGetValue(id, out var c)) return c;
            var env = ConfigMqtt.Actual;
            return string.Equals(host.Trim(), env.Host, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(usuario?.Trim() ?? string.Empty, env.Usuario?.Trim() ?? string.Empty, StringComparison.Ordinal)
                ? env.Contrasena
                : null;
        }

        public static string? Contrasena(ParametrosMqtt p) => Contrasena(p.ConexionId, p.Host, p.Usuario);

        /// <summary>Marca una conexión recién guardada como la que usa la tarjeta "Estación en vivo".</summary>
        public static void Usar(ConexionMqttGuardada conexion, string? contrasena)
        {
            if (!string.IsNullOrEmpty(contrasena))
                lock (clavesSesion) clavesSesion[conexion.Id] = contrasena;
            ConexionesLocal.GuardarEnVivo(conexion);
        }

        /// <summary>Se llama al eliminar una conexión: si era la de la tarjeta, se vuelve a los valores del .env.</summary>
        public static void Olvidar(int conexionId)
        {
            lock (clavesSesion) clavesSesion.Remove(conexionId);
            if (ConexionesLocal.Estado.EnVivo?.Id == conexionId) ConexionesLocal.GuardarEnVivo(null);
        }

        /// <summary>Sensores marcados en "Vincular sensores" de la conexión que usa la tarjeta.</summary>
        public static IReadOnlyCollection<int> SensoresVinculados =>
            Guardada is { } g ? (IReadOnlyCollection<int>?)ConexionesLocal.Extras(g.Id).Sensores ?? Array.Empty<int>() : Array.Empty<int>();

        /// <summary>
        /// Si un mensaje recibido en <paramref name="topico"/> alimenta al sensor: porque su propio tópico MQTT coincide,
        /// o porque está vinculado a la conexión en vivo y el mensaje llegó por su tópico de suscripción.
        /// El valor concreto se toma del payload según el tipo del sensor (ver <see cref="TelemetriaArduino"/>).
        /// </summary>
        public static bool RecibeDe(SensorDto s, string topico, ParametrosMqtt? enVivo = null, IReadOnlyCollection<int>? vinculados = null)
        {
            if (!s.Activo || (s.Protocolo ?? "MQTT").StartsWith("HTTP", StringComparison.OrdinalIgnoreCase)) return false;
            if (TelemetriaArduino.CoincideTopico(s.MqttTopic, topico)) return true;
            vinculados ??= SensoresVinculados;
            if (!vinculados.Contains(s.Id)) return false;
            return TelemetriaArduino.CoincideTopico((enVivo ?? Actual).TopicoSuscripcion, topico);
        }
    }
}
