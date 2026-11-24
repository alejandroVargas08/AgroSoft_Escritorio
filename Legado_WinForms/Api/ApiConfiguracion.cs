using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Trabajo_Janier
{
    public sealed record EstadoTelegram(bool Disponible, bool Vinculado);

    public sealed record CodigoTelegram(string Codigo, DateTime ExpiraEn);

    public static class ApiConfiguracion
    {
        private const string RutaDosPasos = "usuarios/mi-dos-pasos";

        private static readonly HttpClient Cliente = new()
        {
            BaseAddress = new Uri(ApiAuth.UrlBase),
            Timeout = TimeSpan.FromSeconds(30)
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

        public static async Task<EstadoTelegram> EstadoTelegramAsync()
        {
            using var solicitud = CrearSolicitud(HttpMethod.Get, "telegram/vinculacion");
            using var respuesta = await Cliente.SendAsync(solicitud);
            if (!respuesta.IsSuccessStatusCode)
            {
                return new EstadoTelegram(false, false);
            }

            using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            return new EstadoTelegram(true, EsVerdadero(json.RootElement, "vinculado"));
        }

        public static async Task<CodigoTelegram?> GenerarCodigoTelegramAsync()
        {
            using var solicitud = CrearSolicitud(HttpMethod.Post, "telegram/vinculacion/codigo");
            using var respuesta = await Cliente.SendAsync(solicitud);
            if (!respuesta.IsSuccessStatusCode)
            {
                return null;
            }
            return JsonSerializer.Deserialize<CodigoTelegram>(await respuesta.Content.ReadAsStringAsync(), Opciones);
        }

        public static Task<ResultadoOperacion> DesvincularTelegramAsync() =>
            EnviarAsync(HttpMethod.Delete, "telegram/vinculacion", null);

        public static async Task<bool?> EstadoDosPasosAsync()
        {
            using var solicitud = CrearSolicitud(HttpMethod.Get, RutaDosPasos);
            using var respuesta = await Cliente.SendAsync(solicitud);
            if (!respuesta.IsSuccessStatusCode)
            {
                return null;
            }

            using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            return EsVerdadero(json.RootElement, "activo");
        }

        public static Task<ResultadoOperacion> CambiarDosPasosAsync(bool activo) =>
            EnviarAsync(HttpMethod.Patch, RutaDosPasos, new { activo });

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

        private static bool EsVerdadero(JsonElement raiz, string nombre) =>
            raiz.TryGetProperty(nombre, out var valor) && valor.ValueKind == JsonValueKind.True;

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

    public sealed class PreferenciasNotificaciones
    {
        public bool Sensores { get; set; } = true;
        public bool Stock { get; set; } = true;
        public bool Actividades { get; set; } = true;
        public bool Incidencias { get; set; } = true;

        public static PreferenciasNotificaciones Cargar(string correo)
        {
            try
            {
                string ruta = Ruta(correo);
                return File.Exists(ruta)
                    ? JsonSerializer.Deserialize<PreferenciasNotificaciones>(File.ReadAllText(ruta)) ?? new()
                    : new();
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
            {
                return new();
            }
        }

        public void Guardar(string correo) =>
            File.WriteAllText(Ruta(correo), JsonSerializer.Serialize(this));

        private static string Ruta(string correo)
        {
            string carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AgroSoft");
            Directory.CreateDirectory(carpeta);
            var invalidos = Path.GetInvalidFileNameChars();
            string nombre = string.Concat(correo.Trim().ToLowerInvariant().Select(c => invalidos.Contains(c) ? '_' : c));
            return Path.Combine(carpeta, $"notificaciones_{nombre}.json");
        }
    }
}