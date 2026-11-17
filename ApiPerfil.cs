using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Trabajo_Janier
{
    public sealed record PerfilUsuario(int Id, string Nombre, string Apellido, string Correo, string Telefono, string? Ubicacion, string? Rol, bool CorreoVerificado);

    public sealed record EstadoRostroUsuario(bool Configurado, DateTime? ActualizadoEn);

    public static class ApiPerfil
    {
        private static readonly HttpClient Cliente = new()
        {
            BaseAddress = new Uri(ApiAuth.UrlBase),
            Timeout = TimeSpan.FromSeconds(120)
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

        public static async Task<PerfilUsuario> ObtenerAsync()
        {
            using var solicitud = CrearSolicitud(HttpMethod.Get, "usuarios/mi-perfil");
            using var respuesta = await Cliente.SendAsync(solicitud);
            string texto = await respuesta.Content.ReadAsStringAsync();

            if (!respuesta.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(LeerMensaje(texto));
            }

            return JsonSerializer.Deserialize<PerfilUsuario>(texto, Opciones)
                ?? throw new InvalidOperationException("El servidor no devolvió el perfil.");
        }

        public static Task<ResultadoOperacion> ActualizarAsync(string nombre, string apellido, string telefono, string ubicacion) =>
            EnviarAsync(HttpMethod.Patch, "usuarios/mi-perfil", new { nombre, apellido, telefono, ubicacion });

        public static Task<ResultadoOperacion> EliminarRostroAsync() =>
            EnviarAsync(HttpMethod.Delete, "usuarios/mi-rostro", null);

        public static async Task<EstadoRostroUsuario> EstadoRostroAsync()
        {
            using var solicitud = CrearSolicitud(HttpMethod.Get, "usuarios/mi-rostro");
            using var respuesta = await Cliente.SendAsync(solicitud);
            if (!respuesta.IsSuccessStatusCode)
            {
                return new EstadoRostroUsuario(false, null);
            }

            using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            var raiz = json.RootElement;
            bool configurado = raiz.TryGetProperty("fotos", out var fotos) && fotos.ValueKind == JsonValueKind.True;
            DateTime? fecha = null;
            if (raiz.TryGetProperty("actualizadoEn", out var valor) && valor.ValueKind == JsonValueKind.String && valor.TryGetDateTime(out var leida))
            {
                fecha = leida.ToLocalTime();
            }
            return new EstadoRostroUsuario(configurado, fecha);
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
}