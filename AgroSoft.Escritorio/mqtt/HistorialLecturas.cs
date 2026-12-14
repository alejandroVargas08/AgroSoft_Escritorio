using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using AgroSoft.Escritorio.Api;

namespace AgroSoft.Escritorio.Mqtt
{
    /// <summary>
    /// Un registro del historial: el resumen de UNA medida durante un intervalo de muestreo
    /// (por defecto 5 min). <see cref="Fecha"/> es el inicio del intervalo, siempre en UTC.
    /// </summary>
    public sealed class RegistroMuestreo
    {
        /// <summary>Medida del payload: "temperatura", "humedad", "humedad_suelo" o "uv".</summary>
        public string Sensor { get; set; } = string.Empty;

        /// <summary>Inicio del intervalo, en UTC.</summary>
        public DateTime Fecha { get; set; }

        /// <summary>Duración del intervalo en minutos (por si se cambia <see cref="HistorialLecturas.MinutosIntervalo"/>).</summary>
        public int Minutos { get; set; }

        public double Promedio { get; set; }
        public double Minimo { get; set; }
        public double Maximo { get; set; }

        /// <summary>Número de mensajes MQTT que entraron en el promedio.</summary>
        public int Muestras { get; set; }

        /// <summary>Dato inventado por el generador de pruebas (solo Debug). Nunca se escribe en el archivo real.</summary>
        [JsonIgnore]
        public bool Prueba { get; set; }
    }

    /// <summary>Hora de Colombia (America/Bogota, UTC−5 sin horario de verano) para mostrar fechas guardadas en UTC.</summary>
    public static class HoraColombia
    {
        private static readonly TimeZoneInfo Zona = Buscar();

        private static TimeZoneInfo Buscar()
        {
            foreach (var id in new[] { "America/Bogota", "SA Pacific Standard Time" })
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
                catch (Exception) { }
            }
            return TimeZoneInfo.CreateCustomTimeZone("America/Bogota", TimeSpan.FromHours(-5), "Colombia", "Colombia");
        }

        public static DateTime De(DateTime utc) =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc.Kind == DateTimeKind.Local ? utc.ToUniversalTime() : utc, DateTimeKind.Utc), Zona);

        public static DateTime Ahora => De(DateTime.UtcNow);

        /// <summary>Medianoche (hora de Colombia) de <paramref name="diaColombia"/>, en UTC.</summary>
        public static DateTime AUtc(DateTime fechaColombia) =>
            TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(fechaColombia, DateTimeKind.Unspecified), Zona);
    }

    /// <summary>
    /// Historial local de lecturas muestreadas, en %APPDATA%\AgroSoft\historial-lecturas.jsonl
    /// (una línea JSON por registro, solo se añade al final; así guardar cada 5 min no reescribe el archivo).
    /// Al iniciar la app se borran los registros de más de <see cref="DiasConservados"/> días.
    /// Es la fuente de la gráfica "Lecturas de sensores": no depende de que el backend esté encendido.
    /// </summary>
    public static class HistorialLecturas
    {
        /// <summary>
        /// Minutos de cada intervalo de muestreo. Por defecto 5; se puede poner 2.
        /// Debe dividir 60 (1, 2, 3, 4, 5, 6, 10, 12, 15, 20, 30) para que los intervalos caigan en horas exactas.
        /// </summary>
        public const int MinutosIntervalo = 5;

        public static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(MinutosIntervalo);

        public const int DiasConservados = 90;

        public static string Archivo => Path.Combine(Preferencias.Carpeta, "historial-lecturas.jsonl");

        /// <summary>Datos inventados (solo Debug). Archivo aparte para no mezclarlos con los reales.</summary>
        public static string ArchivoPrueba => Path.Combine(Preferencias.Carpeta, "historial-lecturas-PRUEBA.jsonl");

        /// <summary>Se dispara (en un hilo de fondo) cada vez que se guarda un registro o cambian los datos de prueba.</summary>
        public static event Action? Cambiado;

        private static readonly object Candado = new();
        private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        private static List<RegistroMuestreo>? reales;
        private static List<RegistroMuestreo> prueba = new();

        /// <summary>Carga el archivo y borra lo que tenga más de 90 días. Se llama al iniciar la app.</summary>
        public static void Inicializar()
        {
            lock (Candado) Cargar();
        }

        // Debe llamarse con el candado tomado.
        private static List<RegistroMuestreo> Cargar()
        {
            if (reales != null) return reales;
            var limite = DateTime.UtcNow.AddDays(-DiasConservados);
            var (lista, total, danadas) = Leer(Archivo, false);
            reales = lista.Where(r => r.Fecha >= limite).OrderBy(r => r.Fecha).ToList();
            var borrados = lista.Count - reales.Count;
            if (borrados > 0 || danadas > 0)
            {
                Reescribir(Archivo, reales);
                MqttDiag.Log($"[Historial] Limpieza al iniciar: {borrados} registro(s) de más de {DiasConservados} días y {danadas} línea(s) dañada(s) eliminados · quedan {reales.Count}");
            }
#if DEBUG
            prueba = Leer(ArchivoPrueba, true).Lista.Where(r => r.Fecha >= limite).ToList();
#endif
            return reales;
        }

        private static (List<RegistroMuestreo> Lista, int Total, int Danadas) Leer(string ruta, bool esPrueba)
        {
            var lista = new List<RegistroMuestreo>();
            var total = 0;
            var danadas = 0;
            if (!File.Exists(ruta)) return (lista, 0, 0);
            try
            {
                foreach (var linea in File.ReadLines(ruta))
                {
                    if (string.IsNullOrWhiteSpace(linea)) continue;
                    total++;
                    try
                    {
                        var r = JsonSerializer.Deserialize<RegistroMuestreo>(linea, Json);
                        if (r == null || r.Sensor.Length == 0) { danadas++; continue; }
                        r.Fecha = DateTime.SpecifyKind(r.Fecha.Kind == DateTimeKind.Local ? r.Fecha.ToUniversalTime() : r.Fecha, DateTimeKind.Utc);
                        r.Prueba = esPrueba;
                        lista.Add(r);
                    }
                    catch (JsonException) { danadas++; }
                }
            }
            catch (Exception ex)
            {
                MqttDiag.Error($"[Historial] No se pudo leer {ruta}: {ex.Message}");
            }
            return (lista, total, danadas);
        }

        private static string Linea(RegistroMuestreo r) => JsonSerializer.Serialize(r, Json);

        private static void Reescribir(string ruta, IEnumerable<RegistroMuestreo> registros)
        {
            try
            {
                Directory.CreateDirectory(Preferencias.Carpeta);
                var temporal = ruta + ".tmp";
                File.WriteAllLines(temporal, registros.Select(Linea));
                File.Move(temporal, ruta, true);
            }
            catch (Exception ex)
            {
                MqttDiag.Error($"[Historial] No se pudo reescribir {ruta}: {ex.Message}");
            }
        }

        /// <summary>Guarda un registro real al final del archivo y avisa a la gráfica.</summary>
        public static void Agregar(RegistroMuestreo r)
        {
            lock (Candado)
            {
                Cargar().Add(r);
                try
                {
                    Directory.CreateDirectory(Preferencias.Carpeta);
                    File.AppendAllText(Archivo, Linea(r) + Environment.NewLine);
                }
                catch (Exception ex)
                {
                    MqttDiag.Error($"[Historial] No se pudo guardar el registro de {r.Sensor}: {ex.Message}");
                }
            }
            Avisar();
        }

        /// <summary>Registros (reales y, en Debug, de prueba) con inicio en o después de <paramref name="desdeUtc"/>.</summary>
        public static List<RegistroMuestreo> Desde(DateTime desdeUtc)
        {
            lock (Candado)
                return Cargar().Where(r => r.Fecha >= desdeUtc).Concat(prueba.Where(r => r.Fecha >= desdeUtc)).ToList();
        }

        private static void Avisar()
        {
            try { Cambiado?.Invoke(); }
            catch (Exception ex) { MqttDiag.Error($"[Historial] Al avisar del cambio: {ex.Message}"); }
        }

        public static bool HayPrueba
        {
            get { lock (Candado) { Cargar(); return prueba.Count > 0; } }
        }

#if DEBUG
        /// <summary>
        /// SOLO DEBUG. Inventa 30 días de registros en <see cref="ArchivoPrueba"/> (nunca en el archivo real),
        /// sin pisar los intervalos que ya tienen datos reales. La gráfica muestra un aviso mientras existan.
        /// </summary>
        public static int GenerarPrueba(int dias = 30)
        {
            int creados;
            lock (Candado)
            {
                var ocupados = Cargar().Select(r => (r.Sensor, r.Fecha.Ticks / Intervalo.Ticks)).ToHashSet();
                var azar = new Random(20261211);
                var fin = new DateTime(DateTime.UtcNow.Ticks / Intervalo.Ticks * Intervalo.Ticks, DateTimeKind.Utc);
                var lista = new List<RegistroMuestreo>();
                var suelo = 60.0;
                for (var f = fin.AddDays(-dias); f < fin; f += Intervalo)
                {
                    var hora = HoraColombia.De(f);
                    var h = hora.Hour + hora.Minute / 60.0;
                    var dia = Math.Sin((h - 9) / 24 * 2 * Math.PI);       // máximo hacia las 15:00
                    var sol = Math.Max(0, Math.Sin((h - 6) / 12 * Math.PI)); // 6:00 a 18:00
                    suelo -= 0.02 + azar.NextDouble() * 0.01;
                    if (hora.Hour == 6 && hora.Minute == 0 && (hora.Day % 2 == 0 || suelo < 35)) suelo = 62 + azar.NextDouble() * 6; // riego
                    var valores = new Dictionary<string, double>
                    {
                        ["temperatura"] = 22 + 5 * dia + azar.NextDouble() - 0.5,
                        ["humedad"] = 68 - 14 * dia + azar.NextDouble() * 3,
                        ["humedad_suelo"] = suelo,
                        ["uv"] = Math.Round(9 * sol * (0.7 + azar.NextDouble() * 0.3), 1),
                    };
                    // Simula cortes del DHT22: a veces faltan temperatura y humedad.
                    var sinDht = azar.NextDouble() < 0.03;
                    foreach (var (medida, v) in valores)
                    {
                        if (sinDht && medida is "temperatura" or "humedad") continue;
                        if (ocupados.Contains((medida, f.Ticks / Intervalo.Ticks))) continue;
                        var dispersion = medida == "uv" ? 0.3 : 0.4;
                        lista.Add(new RegistroMuestreo
                        {
                            Sensor = medida, Fecha = f, Minutos = MinutosIntervalo, Prueba = true,
                            Promedio = Math.Round(v, 2),
                            Minimo = Math.Round(Math.Max(0, v - dispersion * azar.NextDouble()), 2),
                            Maximo = Math.Round(v + dispersion * azar.NextDouble(), 2),
                            Muestras = MinutosIntervalo * 30,
                        });
                    }
                }
                prueba = lista;
                creados = lista.Count;
                Reescribir(ArchivoPrueba, lista);
            }
            MqttDiag.Log($"[Historial] [PRUEBA] Generados {creados} registros inventados de {dias} días en {ArchivoPrueba}");
            Avisar();
            return creados;
        }

        /// <summary>SOLO DEBUG. Borra el archivo de datos de prueba; los datos reales no se tocan.</summary>
        public static void BorrarPrueba()
        {
            lock (Candado)
            {
                Cargar();
                prueba = new List<RegistroMuestreo>();
                try { if (File.Exists(ArchivoPrueba)) File.Delete(ArchivoPrueba); }
                catch (Exception ex) { MqttDiag.Error($"[Historial] No se pudo borrar {ArchivoPrueba}: {ex.Message}"); }
            }
            MqttDiag.Log("[Historial] [PRUEBA] Datos de prueba borrados");
            Avisar();
        }
#endif
    }

    /// <summary>
    /// Acumula las lecturas MQTT de la estación (llegan cada ~2 s) y, al cerrar cada intervalo de
    /// <see cref="HistorialLecturas.MinutosIntervalo"/> minutos, guarda UN registro por medida con
    /// promedio, mínimo, máximo y número de muestras. Las medidas que no llegan en un mensaje
    /// (p. ej. temperatura/humedad cuando falla el DHT22) simplemente no suman muestras: no alteran las demás.
    /// </summary>
    public sealed class MuestreoLecturas
    {
        public static MuestreoLecturas Instancia { get; } = new();

        private sealed class Acumulado
        {
            public DateTime Inicio;
            public double Suma;
            public double Minimo = double.MaxValue;
            public double Maximo = double.MinValue;
            public int Muestras;
        }

        private readonly object candado = new();
        private readonly Dictionary<string, Acumulado> acumulados = new();
        private Timer? cierre;
        private bool activo;

        private MuestreoLecturas()
        {
            // Al cerrar la app se guarda el intervalo a medias (con las muestras que tenga).
            AppDomain.CurrentDomain.ProcessExit += (_, _) => Volcar(true);
        }

        public void Iniciar()
        {
            lock (candado)
            {
                if (activo) return;
                activo = true;
            }
            MqttService.Instancia.MensajeRecibido += AlRecibir;
            // Cierra los intervalos vencidos aunque dejen de llegar mensajes.
            cierre = new Timer(_ => Volcar(false), null, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10));
            _ = AsegurarSuscripcionAsync();
        }

        public void Detener()
        {
            lock (candado)
            {
                if (!activo) return;
                activo = false;
            }
            MqttService.Instancia.MensajeRecibido -= AlRecibir;
            cierre?.Dispose();
            cierre = null;
            Volcar(true);
        }

        /// <summary>Suscribe el tópico de la estación aunque el backend no tenga sensores registrados.</summary>
        private static async System.Threading.Tasks.Task AsegurarSuscripcionAsync()
        {
            try
            {
                var mqtt = MqttService.Instancia;
                var topico = ConexionEnVivo.Actual.TopicoSuscripcion;
                if (string.IsNullOrWhiteSpace(topico)) return;
                await mqtt.SuscribirAsync(topico);
                if (!mqtt.EstaConectado) await mqtt.ConectarAsync();
            }
            catch (Exception ex)
            {
                MqttDiag.Error($"[Muestreo] No se pudo suscribir el tópico de la estación: {ex.Message}");
            }
        }

        /// <summary>
        /// Intervalos que siguen abiertos (el actual), con el promedio parcial de lo que ha llegado.
        /// No están en el historial todavía: la gráfica los suma para no esperar 5 min al primer punto.
        /// </summary>
        public List<RegistroMuestreo> EnCurso()
        {
            lock (candado)
                return acumulados.Select(kv => Resumen(kv.Key, kv.Value)).OfType<RegistroMuestreo>().ToList();
        }

        private static DateTime InicioIntervalo(DateTime utc) =>
            new(utc.Ticks / HistorialLecturas.Intervalo.Ticks * HistorialLecturas.Intervalo.Ticks, DateTimeKind.Utc);

        private void AlRecibir(string topico, string payload)
        {
            if (!activo) return;
            // Solo la estación de la tarjeta "Estación en vivo" (su tópico de suscripción).
            if (!TelemetriaArduino.CoincideTopico(ConexionEnVivo.Actual.TopicoSuscripcion, topico)) return;
            var lectura = TelemetriaArduino.Interpretar(topico, payload);
            if (lectura == null) return;
            LecturasVivo.Agregar(lectura);

            var utc = lectura.Fecha.ToUniversalTime();
            var inicio = InicioIntervalo(utc);
            var listos = new List<RegistroMuestreo>();
            lock (candado)
            {
                foreach (var (medida, valor) in lectura.Valores)
                {
                    if (!double.IsFinite(valor)) continue;
                    if (acumulados.TryGetValue(medida, out var a) && a.Inicio != inicio)
                    {
                        if (Resumen(medida, a) is { } r) listos.Add(r);
                        acumulados.Remove(medida);
                    }
                    if (!acumulados.TryGetValue(medida, out a)) acumulados[medida] = a = new Acumulado { Inicio = inicio };
                    a.Suma += valor;
                    a.Muestras++;
                    if (valor < a.Minimo) a.Minimo = valor;
                    if (valor > a.Maximo) a.Maximo = valor;
                }
            }
            Guardar(listos);
        }

        /// <summary>Guarda los intervalos ya terminados; con <paramref name="todo"/> también el que está en curso.</summary>
        private void Volcar(bool todo)
        {
            var listos = new List<RegistroMuestreo>();
            var ahora = DateTime.UtcNow;
            lock (candado)
            {
                foreach (var (medida, a) in acumulados.ToList())
                {
                    if (!todo && a.Inicio + HistorialLecturas.Intervalo > ahora) continue;
                    if (Resumen(medida, a) is { } r) listos.Add(r);
                    acumulados.Remove(medida);
                }
            }
            Guardar(listos);
        }

        private static RegistroMuestreo? Resumen(string medida, Acumulado a) => a.Muestras == 0 ? null : new RegistroMuestreo
        {
            Sensor = medida,
            Fecha = a.Inicio,
            Minutos = HistorialLecturas.MinutosIntervalo,
            Promedio = Math.Round(a.Suma / a.Muestras, 3),
            Minimo = a.Minimo,
            Maximo = a.Maximo,
            Muestras = a.Muestras,
        };

        private static void Guardar(List<RegistroMuestreo> registros)
        {
            foreach (var r in registros)
            {
                HistorialLecturas.Agregar(r);
                var desde = HoraColombia.De(r.Fecha);
                MqttDiag.Log(string.Format(CultureInfo.InvariantCulture,
                    "[Muestreo] Registro {0} min guardado · sensor={1} · promedio={2:0.##} (mín {3:0.##}, máx {4:0.##}) · muestras={5} · {6:yyyy-MM-dd HH:mm}–{7:HH:mm} hora Colombia",
                    r.Minutos, r.Sensor, r.Promedio, r.Minimo, r.Maximo, r.Muestras, desde, desde.AddMinutes(r.Minutos)));
            }
        }
    }
}
