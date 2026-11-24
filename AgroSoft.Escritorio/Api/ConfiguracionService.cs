using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api;

public class DosPasosDto
{
    public bool Activo { get; set; }
}

public class TelegramDto
{
    public bool Vinculado { get; set; }
}

public class CodigoTelegramDto
{
    public string Codigo { get; set; } = string.Empty;
    public DateTime ExpiraEn { get; set; }
}

public static class ConfiguracionService
{
    private const string RutaDosPasos = "usuarios/mi-dos-pasos";
    private const string RutaTelegram = "telegram/vinculacion";

    public static Task<RespuestaApi<DosPasosDto>> EstadoDosPasosAsync() =>
        ApiCliente.GetAsync<DosPasosDto>(RutaDosPasos);

    public static Task<RespuestaApi<object>> CambiarDosPasosAsync(bool activo) =>
        ApiCliente.PatchAsync<object>(RutaDosPasos, new { activo });

    public static Task<RespuestaApi<TelegramDto>> EstadoTelegramAsync() =>
        ApiCliente.GetAsync<TelegramDto>(RutaTelegram);

    public static Task<RespuestaApi<CodigoTelegramDto>> GenerarCodigoTelegramAsync() =>
        ApiCliente.PostAsync<CodigoTelegramDto>($"{RutaTelegram}/codigo", null);

    public static Task<RespuestaApi<object>> DesvincularTelegramAsync() =>
        ApiCliente.DeleteAsync<object>(RutaTelegram);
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
            var ruta = Ruta(correo);
            return File.Exists(ruta)
                ? JsonSerializer.Deserialize<PreferenciasNotificaciones>(File.ReadAllText(ruta)) ?? new()
                : new();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return new();
        }
    }

    public string? Guardar(string correo)
    {
        try
        {
            Directory.CreateDirectory(Preferencias.Carpeta);
            File.WriteAllText(Ruta(correo), JsonSerializer.Serialize(this));
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "No se pudo guardar el cambio en este equipo.";
        }
    }

    private static string Ruta(string correo)
    {
        var invalidos = Path.GetInvalidFileNameChars();
        var nombre = string.Concat(correo.Trim().ToLowerInvariant().Select(c => invalidos.Contains(c) ? '_' : c));
        if (nombre.Length == 0) nombre = "anonimo";
        return Path.Combine(Preferencias.Carpeta, $"notificaciones_{nombre}.json");
    }
}
