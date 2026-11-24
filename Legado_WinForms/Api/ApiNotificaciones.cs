using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Trabajo_Janier
{
    public sealed record NotificacionUsuario(int Id, int UsuarioId, string Tipo, string Titulo, string Mensaje, bool Leida, DateTime CreadoEn);

    public sealed record SensorAlertaApi(int Id, int SensorId, decimal Valor, decimal Umbral, string? Tipo, DateTime? FechaAlerta);

    public sealed record SensorApi(int Id, string NombreSensor, string? Unidad);

    public sealed record ActividadResumenApi(int Id, string Nombre);

    public sealed record TareaAsignadaApi(int Id, string Estado, bool Vencida, DateTime? FechaLimite, ActividadResumenApi? Actividad);

    public sealed record NovedadApi(
        int Id,
        string Tipo,
        string Urgencia,
        string Estado,
        string Descripcion,
        int? ActividadId,
        int? InsumoId,
        string? NombreHerramienta,
        string? RespuestaInstructor,
        DateTime? RespondidaEn,
        DateTime CreadoEn);

    public static class ApiNotificaciones
    {
        private static readonly HttpClient Cliente = new()
        {
            BaseAddress = new Uri(ApiAuth.UrlBase),
            Timeout = TimeSpan.FromSeconds(60)
        };

        private static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web);

        private static HttpRequestMessage CrearSolicitud(HttpMethod metodo, string ruta, object? cuerpo = null)
        {
            var solicitud = new HttpRequestMessage(metodo, ruta);
            if (cuerpo != null)
            {
                solicitud.Content = JsonContent.Create(cuerpo);
            }
            solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Sesion.Token);
            return solicitud;
        }

        public static Task<List<NotificacionUsuario>> NotificacionesAsync(int usuarioId) =>
            ListarAsync<NotificacionUsuario>($"notificaciones/{usuarioId}");

        public static Task<ResultadoOperacion> MarcarLeidaAsync(int id) =>
            EnviarAsync(HttpMethod.Patch, $"notificaciones/{id}/leida", null);

        public static Task<List<SensorAlertaApi>> SensorAlertasAsync() => ListarAsync<SensorAlertaApi>("sensor-alertas");

        public static Task<List<SensorApi>> SensoresAsync() => ListarAsync<SensorApi>("sensores");

        public static Task<ResultadoOperacion> AtenderSensorAlertaAsync(int id) =>
            EnviarAsync(HttpMethod.Delete, $"sensor-alertas/{id}", null);

        public static Task<List<InsumoInventario>> InsumosBajoStockAsync() =>
            ListarAsync<InsumoInventario>("inventario/insumos/bajo-stock-minimo");

        public static Task<List<TareaAsignadaApi>> MisTareasAsync() => ListarAsync<TareaAsignadaApi>("mis-tareas");

        public static Task<List<NovedadApi>> MisNovedadesAsync() => ListarAsync<NovedadApi>("mis-novedades");

        public static Task<ResultadoOperacion> ReportarNovedadAsync(object novedad) =>
            EnviarAsync(HttpMethod.Post, "mis-novedades", novedad);

        private static async Task<List<T>> ListarAsync<T>(string ruta)
        {
            using var solicitud = CrearSolicitud(HttpMethod.Get, ruta);
            using var respuesta = await Cliente.SendAsync(solicitud);
            string texto = await respuesta.Content.ReadAsStringAsync();

            if (!respuesta.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(LeerMensaje(texto));
            }

            return JsonSerializer.Deserialize<List<T>>(texto, Opciones) ?? new List<T>();
        }

        private static async Task<ResultadoOperacion> EnviarAsync(HttpMethod metodo, string ruta, object? cuerpo)
        {
            using var solicitud = CrearSolicitud(metodo, ruta, cuerpo);
            using var respuesta = await Cliente.SendAsync(solicitud);
            if (respuesta.IsSuccessStatusCode)
            {
                return new ResultadoOperacion(true, string.Empty);
            }
            return new ResultadoOperacion(false, LeerMensaje(await respuesta.Content.ReadAsStringAsync()));
        }

        private static string LeerMensaje(string texto)
        {
            try
            {
                using var json = JsonDocument.Parse(texto);
                if (!json.RootElement.TryGetProperty("message", out var mensaje))
                {
                    return "No fue posible completar la solicitud.";
                }

                if (mensaje.ValueKind == JsonValueKind.Array && mensaje.GetArrayLength() > 0)
                {
                    return mensaje[0].GetString() ?? "Datos no válidos.";
                }

                return mensaje.GetString() ?? "No fue posible completar la solicitud.";
            }
            catch (JsonException)
            {
                return "El servidor no pudo procesar la solicitud.";
            }
        }
    }

    public static class AlertasAtendidas
    {
        public static HashSet<string> Cargar(string correo)
        {
            try
            {
                string ruta = Ruta(correo);
                return File.Exists(ruta)
                    ? JsonSerializer.Deserialize<HashSet<string>>(File.ReadAllText(ruta)) ?? new HashSet<string>()
                    : new HashSet<string>();
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
            {
                return new HashSet<string>();
            }
        }

        public static void Agregar(string correo, IEnumerable<string> claves)
        {
            var actuales = Cargar(correo);
            actuales.UnionWith(claves);
            try
            {
                File.WriteAllText(Ruta(correo), JsonSerializer.Serialize(actuales));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        private static string Ruta(string correo)
        {
            string carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AgroSoft");
            Directory.CreateDirectory(carpeta);
            var invalidos = Path.GetInvalidFileNameChars();
            string nombre = string.Concat(correo.Trim().ToLowerInvariant().Select(c => invalidos.Contains(c) ? '_' : c));
            return Path.Combine(carpeta, $"alertas_atendidas_{nombre}.json");
        }
    }
}