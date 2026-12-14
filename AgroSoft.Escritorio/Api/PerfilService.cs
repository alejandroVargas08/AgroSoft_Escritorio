using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class ProgramaPerfil
    {
        public string Nombre { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public string Ficha { get; set; } = string.Empty;
        public string? FechaInicio { get; set; }
        public string? FechaFin { get; set; }
        public string Estado { get; set; } = string.Empty;
    }

    public class PerfilUsuario
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string Identificacion { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string? Ubicacion { get; set; }
        public string Estado { get; set; } = string.Empty;
        public bool CorreoVerificado { get; set; }
        public bool DosPasosActivo { get; set; }
        public int RolId { get; set; }
        public string? Rol { get; set; }
        public ProgramaPerfil? ProgramaFormacion { get; set; }
        /// <summary>Ruta de la foto de perfil (/uploads/avatares/...), o null si no tiene.</summary>
        public string? AvatarUrl { get; set; }

        public string NombreCompleto => $"{Nombre} {Apellido}".Trim();
    }

    public static class PerfilService
    {
        public static Task<RespuestaApi<PerfilUsuario>> MiPerfilAsync() =>
            ApiCliente.GetAsync<PerfilUsuario>("usuarios/mi-perfil");

        public static Task<RespuestaApi<PerfilUsuario>> ActualizarAsync(object datos) =>
            ApiCliente.PatchAsync<PerfilUsuario>("usuarios/mi-perfil", datos);

        public static Task<RespuestaApi<object>> DosPasosAsync(int usuarioId, bool activo) =>
            ApiCliente.PatchAsync<object>($"usuarios/{usuarioId}", new { dosPasosActivo = activo });

        public static Task<RespuestaApi<object>> EnviarCodigoContrasenaAsync(string correo) =>
            ApiCliente.PostAsync<object>("email-codes/enviar", new { email = correo, tipo = "restablecer_contrasena" });

        public static Task<RespuestaApi<object>> RestablecerContrasenaAsync(string correo, string codigo, string nuevaContrasena) =>
            ApiCliente.PostAsync<object>("email-codes/restablecer", new { email = correo, codigo, nuevaContrasena });

        public static Task<RespuestaApi<object>> EliminarRostroAsync() =>
            ApiCliente.DeleteAsync<object>("usuarios/mi-rostro");

        // ── Foto de perfil (los mismos endpoints de la web) ─────────────────

        /// <summary>Avisa al encabezado cuando la foto cambia, con los bytes nuevos (o null si se quitó).</summary>
        public static event Action<byte[]?>? FotoCambio;

        public static async Task<byte[]?> DescargarMiFotoAsync(int usuarioId)
        {
            var perfil = await ApiCliente.GetAsync<PerfilUsuario>($"usuarios/{usuarioId}");
            return await DescargarFotoAsync(perfil.Dato?.AvatarUrl);
        }

        public static Task<byte[]?> DescargarFotoAsync(string? ruta) =>
            string.IsNullOrWhiteSpace(ruta) ? Task.FromResult<byte[]?>(null) : ApiCliente.BytesAsync(ruta);

        /// <summary>Sube una foto JPG, PNG o WEBP de máximo 5 MB.</summary>
        public static async Task<RespuestaApi<PerfilUsuario>> SubirFotoAsync(string archivo)
        {
            var bytes = await File.ReadAllBytesAsync(archivo);
            var tipo = Path.GetExtension(archivo).ToLowerInvariant() switch
            {
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => "image/jpeg",
            };
            using var formulario = new MultipartFormDataContent();
            var contenido = new ByteArrayContent(bytes);
            contenido.Headers.ContentType = new MediaTypeHeaderValue(tipo);
            formulario.Add(contenido, "foto", Path.GetFileName(archivo));
            var r = await ApiCliente.PostAsync<PerfilUsuario>("usuarios/mi-perfil/foto", formulario);
            if (r.Ok) FotoCambio?.Invoke(bytes);
            return r;
        }

        public static async Task<RespuestaApi<PerfilUsuario>> QuitarFotoAsync()
        {
            var r = await ApiCliente.DeleteAsync<PerfilUsuario>("usuarios/mi-perfil/foto");
            if (r.Ok) FotoCambio?.Invoke(null);
            return r;
        }
    }
}
