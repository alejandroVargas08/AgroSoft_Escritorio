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
    }
}
