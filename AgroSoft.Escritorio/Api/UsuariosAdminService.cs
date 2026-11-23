using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class SolicitudRegistroDto
    {
        public string RolSolicitado { get; set; } = string.Empty;
        public string? Cargo { get; set; }
        public string? Motivo { get; set; }
        public List<int> FichasACargo { get; set; } = new();
        public string? SolicitadoEn { get; set; }
        public string? ResueltoEn { get; set; }
        public string? MotivoRechazo { get; set; }
    }

    public class UsuarioAdmin
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string Identificacion { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public int RolId { get; set; }
        public int? ProgramaFormacionId { get; set; }
        public string? IdFicha { get; set; }
        public string Estado { get; set; } = string.Empty;
        public SolicitudRegistroDto? Solicitud { get; set; }
        public string? UltimoIngreso { get; set; }
        public string? CreadoEn { get; set; }

        public string NombreCompleto => $"{Nombre} {Apellido}".Trim();
    }

    public class RolSistema
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool EsSistema { get; set; }
        public string? Estado { get; set; }
    }

    public class CreacionUsuario
    {
        public UsuarioAdmin? Usuario { get; set; }
        public string ContrasenaTemporal { get; set; } = string.Empty;
    }

    public class ResultadoContrasena
    {
        public int UsuarioId { get; set; }
        public string? ContrasenaTemporal { get; set; }
    }

    public static class UsuariosAdminService
    {
        public static Task<RespuestaApi<List<UsuarioAdmin>>> ListarAsync() =>
            ApiCliente.GetAsync<List<UsuarioAdmin>>("usuarios");

        public static Task<RespuestaApi<List<UsuarioAdmin>>> SolicitudesAsync() =>
            ApiCliente.GetAsync<List<UsuarioAdmin>>("usuarios/solicitudes");

        public static Task<RespuestaApi<List<RolSistema>>> RolesAsync() =>
            ApiCliente.GetAsync<List<RolSistema>>("roles");

        public static Task<RespuestaApi<List<FichaFormacion>>> ProgramasAsync() =>
            ApiCliente.GetAsync<List<FichaFormacion>>("programas-formacion/todos");

        public static Task<RespuestaApi<UsuarioAdmin>> AprobarAsync(int id, List<int>? fichasACargo)
        {
            object cuerpo = new { };
            if (fichasACargo != null) cuerpo = new { fichasACargo };
            return ApiCliente.PatchAsync<UsuarioAdmin>($"usuarios/{id}/aprobar", cuerpo);
        }

        public static Task<RespuestaApi<UsuarioAdmin>> RechazarAsync(int id, string motivo) =>
            ApiCliente.PatchAsync<UsuarioAdmin>($"usuarios/{id}/rechazar", new { motivo });

        public static Task<RespuestaApi<CreacionUsuario>> CrearAsync(object datos) =>
            ApiCliente.PostAsync<CreacionUsuario>("usuarios/admin", datos);

        public static Task<RespuestaApi<UsuarioAdmin>> CambiarRolAsync(int id, int rolId) =>
            ApiCliente.PatchAsync<UsuarioAdmin>($"usuarios/{id}/rol", new { rolId });

        public static Task<RespuestaApi<UsuarioAdmin>> CambiarProgramaAsync(int id, int? programaFormacionId) =>
            ApiCliente.PatchAsync<UsuarioAdmin>($"usuarios/{id}/programa", new { programaFormacionId });

        public static Task<RespuestaApi<UsuarioAdmin>> CambiarEstadoAsync(int id, string estado) =>
            ApiCliente.PatchAsync<UsuarioAdmin>($"usuarios/{id}", new { estado });

        public static Task<RespuestaApi<ResultadoContrasena>> RestablecerContrasenaAsync(int id, string? nuevaContrasena) =>
            ApiCliente.PatchAsync<ResultadoContrasena>($"usuarios/{id}/contrasena", new { nuevaContrasena });

        public static Task<RespuestaApi<object>> EliminarAsync(int id) =>
            ApiCliente.DeleteAsync<object>($"usuarios/{id}");
    }
}
