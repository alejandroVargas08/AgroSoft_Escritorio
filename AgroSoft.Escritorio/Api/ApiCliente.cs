using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class RespuestaApi<T>
    {
        public bool Ok { get; init; }
        public T? Dato { get; init; }
        public string Mensaje { get; init; } = string.Empty;
        public HttpStatusCode Estado { get; init; }

        public static RespuestaApi<T> Exito(T? dato, HttpStatusCode estado) => new() { Ok = true, Dato = dato, Estado = estado };
        public static RespuestaApi<T> Falla(string mensaje, HttpStatusCode estado = 0) => new() { Ok = false, Mensaje = mensaje, Estado = estado };
    }

    public static class ApiCliente
    {
        public static readonly JsonSerializerOptions Json = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            NumberHandling = JsonNumberHandling.AllowReadingFromString,
        };

        public static string UrlBase { get; } = LeerUrlBase();

        public static HttpClient Http { get; } = new()
        {
            BaseAddress = new Uri(UrlBase),
            Timeout = TimeSpan.FromMinutes(4),
        };

        public static string? Token { get; private set; }

        public static void FijarToken(string? token)
        {
            Token = token;
            Http.DefaultRequestHeaders.Authorization = token == null ? null : new AuthenticationHeaderValue("Bearer", token);
        }

        public static Task<RespuestaApi<T>> GetAsync<T>(string ruta) =>
            EnviarAsync<T>(() => Http.GetAsync(ruta));

        public static Task<RespuestaApi<T>> PostAsync<T>(string ruta, object? cuerpo) =>
            EnviarAsync<T>(() => Http.PostAsJsonAsync(ruta, cuerpo, Json));

        public static Task<RespuestaApi<T>> PostAsync<T>(string ruta, HttpContent contenido) =>
            EnviarAsync<T>(() => Http.PostAsync(ruta, contenido));
        
        public static Task<RespuestaApi<T>> PutAsync<T>(string ruta, object? cuerpo) =>
            EnviarAsync<T>(() => Http.PutAsJsonAsync(ruta, cuerpo, Json));

        public static Task<RespuestaApi<T>> PatchAsync<T>(string ruta, object? cuerpo) =>
            EnviarAsync<T>(() => Http.PatchAsJsonAsync(ruta, cuerpo, Json));

        public static Task<RespuestaApi<T>> DeleteAsync<T>(string ruta) =>
            EnviarAsync<T>(() => Http.DeleteAsync(ruta));

        public static async Task<byte[]?> BytesAsync(string ruta)
        {
            try
            {
                var r = await Http.GetAsync(ruta);
                return r.IsSuccessStatusCode ? await r.Content.ReadAsByteArrayAsync() : null;
            }
            catch
            {
                return null;
            }
        }

        private static async Task<RespuestaApi<T>> EnviarAsync<T>(Func<Task<HttpResponseMessage>> envio)
        {
            try
            {
                using var r = await envio();
                var texto = await r.Content.ReadAsStringAsync();
                if (!r.IsSuccessStatusCode)
                {
                    return RespuestaApi<T>.Falla(MensajeDeError(texto, r.StatusCode), r.StatusCode);
                }
                if (string.IsNullOrWhiteSpace(texto) || typeof(T) == typeof(object))
                {
                    return RespuestaApi<T>.Exito(default, r.StatusCode);
                }
                return RespuestaApi<T>.Exito(JsonSerializer.Deserialize<T>(texto, Json), r.StatusCode);
            }
            catch (TaskCanceledException)
            {
                return RespuestaApi<T>.Falla("El servidor tardó demasiado en responder.");
            }
            catch (HttpRequestException)
            {
                return RespuestaApi<T>.Falla($"No se pudo conectar con el servidor ({UrlBase}).");
            }
            catch (JsonException)
            {
                return RespuestaApi<T>.Falla("El servidor respondió con datos que no se entienden.");
            }
        }

        public static string MensajeDeError(string cuerpo, HttpStatusCode estado)
        {
            try
            {
                using var doc = JsonDocument.Parse(cuerpo);
                if (doc.RootElement.TryGetProperty("message", out var m))
                {
                    if (m.ValueKind == JsonValueKind.Array && m.GetArrayLength() > 0) return m[0].GetString() ?? "Error";
                    if (m.ValueKind == JsonValueKind.String) return m.GetString() ?? "Error";
                }
            }
            catch (JsonException)
            {
            }
            return estado switch
            {
                HttpStatusCode.Unauthorized => "Tu sesión expiró. Vuelve a iniciar sesión.",
                HttpStatusCode.Forbidden => "No tienes permiso para esta acción.",
                HttpStatusCode.NotFound => "No se encontró lo que buscabas.",
                _ => "No se pudo completar la acción.",
            };
        }

        private static string LeerUrlBase()
        {
            var url = Environment.GetEnvironmentVariable("AGROSOFT_API_URL");
            var archivo = Path.Combine(AppContext.BaseDirectory, "agrosoft.config.json");
            if (string.IsNullOrWhiteSpace(url) && File.Exists(archivo))
            {
                try
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(archivo));
                    if (doc.RootElement.TryGetProperty("apiUrl", out var valor)) url = valor.GetString();
                }
                catch (JsonException)
                {
                }
            }
            url = string.IsNullOrWhiteSpace(url) ? "http://localhost:3000/api/" : url.Trim();
            return url.EndsWith('/') ? url : url + "/";
        }
    }
}
