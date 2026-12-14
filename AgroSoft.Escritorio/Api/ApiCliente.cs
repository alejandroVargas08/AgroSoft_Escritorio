using System;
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

    /// <summary>
    /// Lee un número aunque venga como texto ("12.50") o en null (queda en 0).
    /// El backend guarda algunos decimales como texto y deja columnas opcionales vacías.
    /// </summary>
    public sealed class NumeroTolerante<T> : JsonConverter<T> where T : struct
    {
        public override bool HandleNull => true;

        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            double valor = 0;
            if (reader.TokenType == JsonTokenType.Number) valor = reader.GetDouble();
            else if (reader.TokenType == JsonTokenType.String)
            {
                double.TryParse(reader.GetString(), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out valor);
            }
            else if (reader.TokenType != JsonTokenType.Null) throw new JsonException();
            return typeof(T) == typeof(int) ? (T)(object)(int)Math.Round(valor) : (T)(object)valor;
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            if (value is int i) writer.WriteNumberValue(i);
            else writer.WriteNumberValue(Convert.ToDouble(value));
        }
    }

    public static class ApiCliente
    {
        public static readonly JsonSerializerOptions Json = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            NumberHandling = JsonNumberHandling.AllowReadingFromString,
            // Un número que llega en null (p. ej. costoManoObra sin calcular) se lee como 0
            // en vez de tumbar toda la lista con "datos que no se entienden"
            Converters = { new NumeroTolerante<double>(), new NumeroTolerante<int>() },
        };

        public static string UrlBase { get; } = Preferencias.ResolverUrl().Url;

        public static bool Configurado => UrlBase.Length > 0;

        public static HttpClient Http { get; } = new()
        {
            BaseAddress = UrlBase.Length > 0 ? new Uri(UrlBase) : null,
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
            if (!Configurado) return null;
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
            if (!Configurado)
            {
                return RespuestaApi<T>.Falla("No hay un servidor configurado. Define AGROSOFT_API_URL en el archivo .env o en Configuración.");
            }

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
                return RespuestaApi<T>.Falla("No se pudo conectar con el servidor. Revisa tu conexión o la dirección configurada.");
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
    }
}
