using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Trabajo_Janier
{
    public sealed record ResultadoLogin(bool Exitoso, int Status, string Mensaje, string Token, string Nombre, string Correo);

    public sealed record ResultadoRegistro(bool Exitoso, string Mensaje, bool RequiereAprobacion);

    public sealed record ResultadoOperacion(bool Exitoso, string Mensaje);

    public sealed record EstadoReconocimiento(bool EsAdministrador, int Usuarios, int FotosReferencia, bool Listo);

    public sealed record ProgramaFormacion(int Id, string Nombre, string Ficha)
    {
        public override string ToString() => $"{Nombre} — Ficha {Ficha}";
    }

    public static class Sesion
    {
        public static string Token { get; set; } = string.Empty;
        public static string Nombre { get; set; } = string.Empty;
        public static string Correo { get; set; } = string.Empty;
    }

    public static class ApiAuth
    {
        public const string UrlBase = "http://localhost:3000/api/";

        private static readonly HttpClient Cliente = new()
        {
            BaseAddress = new Uri(UrlBase),
            Timeout = TimeSpan.FromSeconds(120)
        };

        private static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web);

        public static Task<ResultadoLogin> LoginAsync(string correo, string password) =>
            EnviarLoginAsync("usuarios/login", new { correo, password });

        public static Task<ResultadoLogin> LoginRostroAsync(string correo, string[] imagenes) =>
            EnviarLoginAsync("usuarios/login-rostro", new { correo, imagenes });

        private static async Task<ResultadoLogin> EnviarLoginAsync(string ruta, object cuerpo)
        {
            using var respuesta = await Cliente.PostAsJsonAsync(ruta, cuerpo);
            string texto = await respuesta.Content.ReadAsStringAsync();
            int status = (int)respuesta.StatusCode;

            try
            {
                using var json = JsonDocument.Parse(texto);
                var raiz = json.RootElement;

                                if (respuesta.IsSuccessStatusCode)
                {
                    if (raiz.TryGetProperty("requiereDosPasos", out var dosPasos) && dosPasos.ValueKind == JsonValueKind.True)
                    {
                        return new ResultadoLogin(false, status,
                            "Tu cuenta tiene activa la verificación en dos pasos. Por ahora inicia sesión desde la versión web.",
                            string.Empty, string.Empty, string.Empty);
                    }

                    var usuario = raiz.GetProperty("usuario");
                    return new ResultadoLogin(true, status, string.Empty,
                        raiz.GetProperty("access_token").GetString() ?? string.Empty,
                        usuario.GetProperty("nombre").GetString() ?? string.Empty,
                        usuario.GetProperty("correo").GetString() ?? string.Empty);
                }

                return new ResultadoLogin(false, status, LeerMensaje(raiz), string.Empty, string.Empty, string.Empty);
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
            {
                return new ResultadoLogin(false, status, "El servidor devolvió una respuesta no válida.", string.Empty, string.Empty, string.Empty);
            }
        }

        public static async Task<ResultadoRegistro> RegistrarAsync(Dictionary<string, object?> datos)
        {
            using var respuesta = await Cliente.PostAsJsonAsync("usuarios", datos);
            string texto = await respuesta.Content.ReadAsStringAsync();

            try
            {
                using var json = JsonDocument.Parse(texto);
                var raiz = json.RootElement;

                if (respuesta.IsSuccessStatusCode)
                {
                    return new ResultadoRegistro(true, string.Empty, EsVerdadero(raiz, "requiereAprobacion"));
                }

                return new ResultadoRegistro(false, LeerMensaje(raiz), false);
            }
            catch (JsonException)
            {
                return new ResultadoRegistro(false, "El servidor devolvió una respuesta no válida.", false);
            }
        }

        public static async Task<List<ProgramaFormacion>> ObtenerProgramasAsync()
        {
            return await Cliente.GetFromJsonAsync<List<ProgramaFormacion>>("programas-formacion", Opciones)
                ?? new List<ProgramaFormacion>();
        }

        public static async Task<bool> TieneRostroAsync()
        {
            using var respuesta = await EnviarConTokenAsync(HttpMethod.Get, "usuarios/mi-rostro");
            if (!respuesta.IsSuccessStatusCode)
            {
                return true;
            }

            using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            return EsVerdadero(json.RootElement, "fotos");
        }

        public static Task<ResultadoOperacion> GuardarRostroAsync(string[] fotos) =>
            OperacionAsync("usuarios/mi-rostro", new { fotos });

        public static Task<ResultadoOperacion> AgregarReferenciaAsync(string[] fotos) =>
            OperacionAsync("usuarios/rostros/referencias", new { fotos });

        public static async Task<EstadoReconocimiento> EstadoReconocimientoAsync()
        {
            using var respuesta = await EnviarConTokenAsync(HttpMethod.Get, "usuarios/rostros/estado");
            if (!respuesta.IsSuccessStatusCode)
            {
                return new EstadoReconocimiento(false, 0, 0, false);
            }

            using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            var raiz = json.RootElement;
            return new EstadoReconocimiento(
                true,
                raiz.GetProperty("usuarios").GetInt32(),
                raiz.GetProperty("fotosReferencia").GetInt32(),
                EsVerdadero(raiz, "listo"));
        }

        private static async Task<HttpResponseMessage> EnviarConTokenAsync(HttpMethod metodo, string ruta, object? cuerpo = null)
        {
            using var solicitud = new HttpRequestMessage(metodo, ruta);
            if (cuerpo != null)
            {
                solicitud.Content = JsonContent.Create(cuerpo);
            }
            solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Sesion.Token);
            return await Cliente.SendAsync(solicitud);
        }

        private static async Task<ResultadoOperacion> OperacionAsync(string ruta, object cuerpo)
        {
            using var respuesta = await EnviarConTokenAsync(HttpMethod.Post, ruta, cuerpo);
            if (respuesta.IsSuccessStatusCode)
            {
                return new ResultadoOperacion(true, string.Empty);
            }

            try
            {
                using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
                return new ResultadoOperacion(false, LeerMensaje(json.RootElement));
            }
            catch (JsonException)
            {
                return new ResultadoOperacion(false, "El servidor no pudo procesar la solicitud.");
            }
        }

        private static bool EsVerdadero(JsonElement raiz, string nombre) =>
            raiz.TryGetProperty(nombre, out var valor) && valor.ValueKind == JsonValueKind.True;

        private static string LeerMensaje(JsonElement raiz)
        {
            if (!raiz.TryGetProperty("message", out var mensaje))
            {
                return "No fue posible completar la solicitud.";
            }

            if (mensaje.ValueKind == JsonValueKind.Array && mensaje.GetArrayLength() > 0)
            {
                return mensaje[0].GetString() ?? "Datos no válidos.";
            }

            return mensaje.GetString() ?? "No fue posible completar la solicitud.";
        }
    }
}