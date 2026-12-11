using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class TipoSensor
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Unidad { get; set; } = string.Empty;
        public int Decimales { get; set; }
        public string? Descripcion { get; set; }
        public int TtlMinutos { get; set; }
    }

    public class LecturaSensor
    {
        public int Id { get; set; }
        public int SensorId { get; set; }
        public string Valor { get; set; } = string.Empty;
        public string FechaLectura { get; set; } = string.Empty;
        public string Unidad { get; set; } = string.Empty;
        public string? Observaciones { get; set; }

        public double? Numero => double.TryParse(Valor, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;

        public DateTime? Fecha => ConexionesService.FechaLocal(FechaLectura);
    }

    public class AlertaSensor
    {
        public int Id { get; set; }
        public int SensorId { get; set; }
        public double Valor { get; set; }
        public double Umbral { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string FechaAlerta { get; set; } = string.Empty;
        public int? LoteId { get; set; }
        public int? SubLoteId { get; set; }

        /// <summary>"activa", "normalizada" (la lectura volvió al rango) o "descartada".</summary>
        public string? Estado { get; set; }
        public string? ResueltaEn { get; set; }
        public double? ValorNormalizado { get; set; }

        public DateTime? Fecha => ConexionesService.FechaLocal(FechaAlerta);

        /// <summary>El backend ya la cerró (normalizada o descartada).</summary>
        public bool CerradaEnBackend =>
            !string.IsNullOrWhiteSpace(ResueltaEn) ||
            (!string.IsNullOrWhiteSpace(Estado) && !string.Equals(Estado, "activa", StringComparison.OrdinalIgnoreCase));
    }

    public class SensorIot : SensorDto
    {
        public int? GlobalConfigId { get; set; }
    }

    public class ConexionIot
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Agente { get; set; } = string.Empty;
        public int Puerto { get; set; }
        public string Protocolo { get; set; } = string.Empty;
        public string? NombreUsuario { get; set; }
        public string? PrefijoTema { get; set; }
        public string? TemasPredeterminados { get; set; }
        public string? TemasPersonalizados { get; set; }
        public int? LoteId { get; set; }
        public int? SubLoteId { get; set; }
        public bool Activo { get; set; } = true;

        public bool EsHttp => Protocolo.StartsWith("HTTP", StringComparison.OrdinalIgnoreCase);
    }

    public class ExtrasConexion
    {
        public string ClientId { get; set; } = string.Empty;
        public int Qos { get; set; } = 1;
        public bool Tls { get; set; }
        public string TopicoPublicacion { get; set; } = string.Empty;
        public string Metodo { get; set; } = "GET";
        public string Autenticacion { get; set; } = "Ninguna";
        public int Intervalo { get; set; } = 60;
        public string Formato { get; set; } = "JSON";
        public bool? Activo { get; set; }
        public List<int>? Sensores { get; set; }
    }

    /// <summary>
    /// Copia local de la conexión MQTT que usa la tarjeta "Estación en vivo" (la última guardada en el formulario).
    /// Se guarda en conexiones.json para poder conectarse al arrancar sin esperar al backend.
    /// La contraseña NO se guarda aquí (ver <see cref="Mqtt.ConexionEnVivo.Contrasena(int?, string, string?)"/>).
    /// </summary>
    public class ConexionMqttGuardada
    {
        public int Id { get; set; }
        public string Host { get; set; } = string.Empty;
        public int Puerto { get; set; } = 8883;
        public bool Tls { get; set; } = true;
        public string? Usuario { get; set; }
        public string TopicoSuscripcion { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty;
        public int Qos { get; set; } = 1;
    }

    public class EstadoConexionesLocal
    {
        public Dictionary<int, ExtrasConexion> Conexiones { get; set; } = new();
        public List<int> AlertasResueltas { get; set; } = new();
        public ConexionMqttGuardada? EnVivo { get; set; }
    }

    public record ResultadoPrueba(bool Ok, long Milisegundos, string Mensaje);

    public static class PermisosSensores
    {
        public const string Gestionar = "sensores.gestionar";
    }

    public static class ConexionesLocal
    {
        private static EstadoConexionesLocal? estado;

        private static string Archivo => Path.Combine(Preferencias.Carpeta, "conexiones.json");

        public static EstadoConexionesLocal Estado
        {
            get
            {
                if (estado != null) return estado;
                try
                {
                    estado = File.Exists(Archivo)
                        ? JsonSerializer.Deserialize<EstadoConexionesLocal>(File.ReadAllText(Archivo)) ?? new EstadoConexionesLocal()
                        : new EstadoConexionesLocal();
                }
                catch (Exception)
                {
                    estado = new EstadoConexionesLocal();
                }
                return estado;
            }
        }

        public static ExtrasConexion Extras(int id) =>
            Estado.Conexiones.TryGetValue(id, out var e) ? e : new ExtrasConexion();

        public static void GuardarExtras(int id, ExtrasConexion extras)
        {
            Estado.Conexiones[id] = extras;
            Guardar();
        }

        public static void QuitarExtras(int id)
        {
            Estado.Conexiones.Remove(id);
            Guardar();
        }

        public static void GuardarEnVivo(ConexionMqttGuardada? conexion)
        {
            Estado.EnVivo = conexion;
            Guardar();
        }

        public static bool Resuelta(int alertaId) => Estado.AlertasResueltas.Contains(alertaId);

        public static void MarcarResuelta(int alertaId)
        {
            if (Estado.AlertasResueltas.Contains(alertaId)) return;
            Estado.AlertasResueltas.Add(alertaId);
            Guardar();
        }

        private static void Guardar()
        {
            try
            {
                Directory.CreateDirectory(Preferencias.Carpeta);
                File.WriteAllText(Archivo, JsonSerializer.Serialize(Estado, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (Exception)
            {
            }
        }
    }

    public static class ConexionesService
    {
        public static Task<RespuestaApi<List<TipoSensor>>> TiposAsync() =>
            ApiCliente.GetAsync<List<TipoSensor>>("tipos-sensores");

        public static Task<RespuestaApi<List<SensorIot>>> SensoresAsync() =>
            ApiCliente.GetAsync<List<SensorIot>>("sensores");

        /// <summary>Lecturas del sensor ordenadas por fecha. Con <paramref name="desde"/> solo las posteriores a esa fecha.</summary>
        public static Task<RespuestaApi<List<LecturaSensor>>> LecturasAsync(int sensorId, DateTime? desde = null) =>
            ApiCliente.GetAsync<List<LecturaSensor>>(desde is DateTime d
                ? $"sensor-lecturas/sensor/{sensorId}?desde={Uri.EscapeDataString(Mqtt.RegistroLecturas.Iso(d))}"
                : $"sensor-lecturas/sensor/{sensorId}");

        /// <summary>Guarda una lectura. El backend actualiza el último valor del sensor y abre o cierra su alerta.</summary>
        public static Task<RespuestaApi<LecturaSensor>> RegistrarLecturaAsync(int sensorId, double valor, DateTime fecha, string? unidad) =>
            ApiCliente.PostAsync<LecturaSensor>("sensor-lecturas", new
            {
                sensorId,
                valor = valor.ToString(CultureInfo.InvariantCulture),
                fechaLectura = Mqtt.RegistroLecturas.Iso(fecha),
                unidad = unidad ?? string.Empty,
            });

        public static Task<RespuestaApi<List<AlertaSensor>>> AlertasAsync(int sensorId) =>
            ApiCliente.GetAsync<List<AlertaSensor>>($"sensor-alertas/sensor/{sensorId}");

        public static Task<RespuestaApi<List<AlertaSensor>>> TodasAlertasAsync() =>
            ApiCliente.GetAsync<List<AlertaSensor>>("sensor-alertas");

        public static Task<RespuestaApi<SensorDto>> CrearSensorAsync(object datos) =>
            ApiCliente.PostAsync<SensorDto>("sensores", datos);

        public static Task<RespuestaApi<TipoSensor>> CrearTipoAsync(string nombre, string unidad, int decimales, int ttlMinutos, string? descripcion) =>
            ApiCliente.PostAsync<TipoSensor>("tipos-sensores", new { nombre, unidad, decimales, ttlMinutos, descripcion });

        public static Task<RespuestaApi<object>> EliminarSensorAsync(int id) =>
            ApiCliente.DeleteAsync<object>($"sensores/{id}");

        public static Task<RespuestaApi<List<ConexionIot>>> ConexionesAsync() =>
            ApiCliente.GetAsync<List<ConexionIot>>("iot-global-config");

        public static Task<RespuestaApi<ConexionIot>> CrearConexionAsync(object datos) =>
            ApiCliente.PostAsync<ConexionIot>("iot-global-config", datos);

        public static Task<RespuestaApi<ConexionIot>> ActualizarConexionAsync(int id, object datos) =>
            ApiCliente.PatchAsync<ConexionIot>($"iot-global-config/{id}", datos);

        public static Task<RespuestaApi<object>> EliminarConexionAsync(int id) =>
            ApiCliente.DeleteAsync<object>($"iot-global-config/{id}");

        public static DateTime? FechaLocal(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return null;
            return DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var f)
                ? f.ToLocalTime()
                : null;
        }

        public static string Host(string agente)
        {
            var texto = agente.Trim();
            var separador = texto.IndexOf("://", StringComparison.Ordinal);
            if (separador >= 0) texto = texto[(separador + 3)..];
            var barra = texto.IndexOf('/');
            if (barra >= 0) texto = texto[..barra];
            var dosPuntos = texto.LastIndexOf(':');
            if (dosPuntos > 0) texto = texto[..dosPuntos];
            return texto;
        }

        /// <summary>Prueba real con MQTTnet (TLS, credenciales, suscripción y espera de un mensaje). Ver <see cref="Mqtt.PruebaMqtt"/>.</summary>
        public static Task<ResultadoPrueba> ProbarMqttAsync(Mqtt.ParametrosMqtt parametros, string? contrasena) =>
            Mqtt.PruebaMqtt.EjecutarAsync(parametros, contrasena);

        public static async Task<ResultadoPrueba> ProbarHttpAsync(string url, string metodo)
        {
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                return new ResultadoPrueba(false, 0, "Escribe una URL válida que empiece por http:// o https://.");

            var reloj = Stopwatch.StartNew();
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
                using var peticion = new HttpRequestMessage(metodo == "POST" ? HttpMethod.Post : HttpMethod.Get, uri);
                using var respuesta = await http.SendAsync(peticion, HttpCompletionOption.ResponseHeadersRead);
                reloj.Stop();
                var codigo = (int)respuesta.StatusCode;
                return respuesta.IsSuccessStatusCode
                    ? new ResultadoPrueba(true, reloj.ElapsedMilliseconds, $"Conexión exitosa · {reloj.ElapsedMilliseconds} ms")
                    : new ResultadoPrueba(false, reloj.ElapsedMilliseconds, $"El endpoint respondió HTTP {codigo} · {reloj.ElapsedMilliseconds} ms");
            }
            catch (TaskCanceledException)
            {
                return new ResultadoPrueba(false, reloj.ElapsedMilliseconds, "El endpoint no respondió (tiempo agotado).");
            }
            catch (Exception ex)
            {
                return new ResultadoPrueba(false, reloj.ElapsedMilliseconds, $"No se pudo conectar. {ex.Message}");
            }
        }

        public static Task<ResultadoPrueba> ProbarAsync(ConexionIot conexion)
        {
            var extras = ConexionesLocal.Extras(conexion.Id);
            if (conexion.EsHttp) return ProbarHttpAsync(conexion.Agente, extras.Metodo);

            var host = Host(conexion.Agente);
            var parametros = new Mqtt.ParametrosMqtt(
                host,
                conexion.Puerto,
                extras.Tls || string.Equals(conexion.Protocolo, "MQTTS", StringComparison.OrdinalIgnoreCase),
                conexion.NombreUsuario,
                conexion.PrefijoTema?.Trim() ?? string.Empty,
                string.IsNullOrWhiteSpace(extras.ClientId) ? Mqtt.ConexionEnVivo.ClientIdPorDefecto : extras.ClientId,
                extras.Qos,
                conexion.Id);
            return ProbarMqttAsync(parametros, Mqtt.ConexionEnVivo.Contrasena(conexion.Id, host, conexion.NombreUsuario));
        }
    }
}
