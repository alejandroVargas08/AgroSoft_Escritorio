using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;

namespace AgroSoft.Escritorio.Mqtt
{
    /// <summary>
    /// Guarda en el backend (POST sensor-lecturas) las lecturas MQTT de los sensores registrados.
    /// El Arduino publica cada 2 s, pero no se guarda cada mensaje: se envía una lectura por sensor
    /// cada <see cref="Intervalo"/> y, además, de inmediato cuando el valor entra o sale del rango
    /// del sensor. El backend usa esa lectura para abrir o cerrar la alerta (una sola por salida de rango).
    /// Funciona mientras haya una sesión iniciada, en cualquier pantalla.
    /// </summary>
    public sealed class RegistroLecturas
    {
        public static RegistroLecturas Instancia { get; } = new();

        /// <summary>Cada cuánto se guarda una lectura de un sensor que sigue dentro (o fuera) del rango.</summary>
        public static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(60);

        /// <summary>Tras un envío fallido (backend caído, sin red) no se reintenta antes de este tiempo.</summary>
        private static readonly TimeSpan EsperaTrasFallo = TimeSpan.FromSeconds(15);

        /// <summary>Cada cuánto se vuelve a pedir la lista de sensores, por si se creó o borró alguno.</summary>
        private static readonly TimeSpan RecargaSensores = TimeSpan.FromMinutes(2);

        private sealed class EstadoSensor
        {
            public DateTime? UltimoEnvio;
            /// <summary>Si la última lectura guardada estaba fuera de rango. Null: aún no se guardó ninguna.</summary>
            public bool? FueraEnviado;
            public DateTime? FalloEn;
            public bool Enviando;
        }

        private readonly object candado = new();
        private readonly Dictionary<int, EstadoSensor> estados = new();
        private readonly SemaphoreSlim cola = new(1, 1);
        private List<SensorDto> sensores = new();
        private Timer? recarga;
        private bool activo;

        private RegistroLecturas() { }

        /// <summary>Se llama al iniciar sesión.</summary>
        public void Iniciar()
        {
            lock (candado)
            {
                if (activo) return;
                activo = true;
            }
            MqttService.Instancia.MensajeRecibido += AlRecibir;
            LogDiag("Iniciar(): RegistroLecturas activo"); // TEMP-DIAG
            recarga = new Timer(_ => _ = RecargarSensoresAsync(), null, TimeSpan.Zero, RecargaSensores);
        }

        /// <summary>Se llama al cerrar sesión: deja de guardar lecturas.</summary>
        public void Detener()
        {
            lock (candado)
            {
                if (!activo) return;
                activo = false;
                sensores = new List<SensorDto>();
                estados.Clear();
            }
            MqttService.Instancia.MensajeRecibido -= AlRecibir;
            recarga?.Dispose();
            recarga = null;
        }

        /// <summary>Permite que una pantalla que ya descargó los sensores actualice la lista sin esperar a la recarga.</summary>
        public void ActualizarSensores(IEnumerable<SensorDto> lista)
        {
            var mqtt = lista.Where(EsSensorMqtt).ToList();
            lock (candado)
            {
                if (!activo) return;
                sensores = mqtt;
                var ids = mqtt.Select(s => s.Id).ToHashSet();
                foreach (var id in estados.Keys.Where(id => !ids.Contains(id)).ToList()) estados.Remove(id);
            }
            _ = SuscribirAsync(mqtt);
        }

        public static bool EsSensorMqtt(SensorDto s) =>
            s.Activo && !string.IsNullOrWhiteSpace(s.MqttTopic) &&
            !(s.Protocolo ?? "MQTT").StartsWith("HTTP", StringComparison.OrdinalIgnoreCase);

        private async Task RecargarSensoresAsync()
        {
            if (!activo) return;
            try
            {
                var r = await ConexionesService.SensoresAsync();
                // TEMP-DIAG
                LogDiag($"GET sensores -> Ok={r.Ok} HTTP={(int)r.Estado} total={r.Dato?.Count.ToString() ?? "null"} " +
                        $"mqtt={r.Dato?.Count(EsSensorMqtt).ToString() ?? "null"} msg='{r.Mensaje}' " +
                        $"topics=[{string.Join(", ", r.Dato?.Select(s => $"{s.Id}:{s.MqttTopic}:{s.Medida}:activo={s.Activo}") ?? Array.Empty<string>())}]");
                if (r.Ok && r.Dato != null) ActualizarSensores(r.Dato);
            }
            catch (Exception ex) { LogDiag("GET sensores excepción: " + ex.Message); } // TEMP-DIAG
        }

        private static async Task SuscribirAsync(List<SensorDto> lista)
        {
            if (lista.Count == 0) return;
            var mqtt = MqttService.Instancia;
            try
            {
                foreach (var topico in lista.Select(s => s.MqttTopic!.Trim()).Distinct())
                    await mqtt.SuscribirAsync(topico);
                if (!mqtt.EstaConectado) await mqtt.ConectarAsync();
            }
            catch (Exception) { }
        }

        // Llega en un hilo de MQTTnet: no se bloquea, los envíos van en segundo plano.
        private void AlRecibir(string topico, string payload)
        {
            if (!activo) return;
            var lectura = TelemetriaArduino.Interpretar(topico, payload);
            if (lectura == null) return;

            var pendientes = new List<(SensorDto Sensor, double Valor, bool Fuera)>();
            lock (candado)
            {
                foreach (var s in sensores)
                {
                    if (!TelemetriaArduino.CoincideTopico(s.MqttTopic, lectura.Topico)) continue;
                    // Cada sensor toma el campo del JSON que le corresponde según su tipo
                    // (temperatura, humedad, humedad_suelo o uv). Si no vino, no se guarda nada.
                    if (!lectura.Valores.TryGetValue(s.Medida, out var valor)) continue;

                    if (!estados.TryGetValue(s.Id, out var e)) estados[s.Id] = e = new EstadoSensor();
                    if (e.Enviando) continue;
                    if (e.FalloEn is DateTime f && lectura.Fecha - f < EsperaTrasFallo) continue;

                    var fuera = FueraDeRango(s, valor);
                    var cambioDeRango = e.FueraEnviado != fuera;
                    var tocaPeriodico = e.UltimoEnvio is not DateTime u || lectura.Fecha - u >= Intervalo;
                    if (!cambioDeRango && !tocaPeriodico) continue;

                    e.Enviando = true;
                    pendientes.Add((s, valor, fuera));
                }
            }

            foreach (var (s, valor, fuera) in pendientes)
                _ = EnviarAsync(s, valor, fuera, lectura.Fecha);
        }

        /// <summary>Misma regla que el backend (RangoOperativo.evaluar): fuera si es menor que el mínimo o mayor que el máximo.</summary>
        private static bool FueraDeRango(SensorDto s, double valor) =>
            (s.ValorMinimoSensor is double min && valor < min) || (s.ValorMaximoSensor is double max && valor > max);

        private async Task EnviarAsync(SensorDto s, double valor, bool fuera, DateTime fecha)
        {
            var ok = false;
            await cola.WaitAsync();
            try
            {
                var r = await ConexionesService.RegistrarLecturaAsync(s.Id, valor, fecha, s.Unidad);
                ok = r.Ok;
            }
            catch (Exception) { }
            finally
            {
                cola.Release();
            }

            lock (candado)
            {
                if (!estados.TryGetValue(s.Id, out var e)) return;
                e.Enviando = false;
                if (ok)
                {
                    e.UltimoEnvio = fecha;
                    e.FueraEnviado = fuera;
                    e.FalloEn = null;
                }
                else
                {
                    e.FalloEn = fecha;
                }
            }
        }

        // TEMP-DIAG: borrar al terminar el diagnóstico. Escribe en %APPDATA%\AgroSoft\diag-registro-lecturas.log
        private static void LogDiag(string texto)
        {
            try
            {
                System.IO.Directory.CreateDirectory(Preferencias.Carpeta);
                System.IO.File.AppendAllText(System.IO.Path.Combine(Preferencias.Carpeta, "diag-registro-lecturas.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {texto}{Environment.NewLine}");
            }
            catch (Exception) { }
        }

        internal static string Iso(DateTime fecha) =>
            fecha.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
    }
}
