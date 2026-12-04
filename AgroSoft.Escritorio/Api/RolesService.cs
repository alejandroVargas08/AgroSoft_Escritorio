using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class PermisoSistema
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? Estado { get; set; }
    }

    public class RolPermisoDto
    {
        public int Id { get; set; }
        public int RolId { get; set; }
        public int PermisoId { get; set; }
    }

    public static class RolesService
    {
        public static Task<RespuestaApi<List<PermisoSistema>>> PermisosAsync() =>
            ApiCliente.GetAsync<List<PermisoSistema>>("permisos");

        public static Task<RespuestaApi<PermisoSistema>> CrearPermisoAsync(string nombre, string descripcion) =>
            ApiCliente.PostAsync<PermisoSistema>("permisos", new { nombre, descripcion });

        public static Task<RespuestaApi<List<RolPermisoDto>>> PermisosDeRolAsync(int rolId) =>
            ApiCliente.GetAsync<List<RolPermisoDto>>($"rol-permisos/{rolId}");

        public static Task<RespuestaApi<RolPermisoDto>> AsignarAsync(int rolId, int permisoId) =>
            ApiCliente.PostAsync<RolPermisoDto>("rol-permisos", new { rolId, permisoId });

        public static Task<RespuestaApi<object>> QuitarAsync(int rolId, int permisoId) =>
            ApiCliente.DeleteAsync<object>($"rol-permisos/{rolId}/{permisoId}");

        public static Task<RespuestaApi<RolSistema>> CrearRolAsync(object datos) =>
            ApiCliente.PostAsync<RolSistema>("roles", datos);

        public static Task<RespuestaApi<RolSistema>> ActualizarRolAsync(int id, object datos) =>
            ApiCliente.PutAsync<RolSistema>($"roles/{id}", datos);

        public static Task<RespuestaApi<object>> EliminarRolAsync(int id) =>
            ApiCliente.DeleteAsync<object>($"roles/{id}");
    }
}
