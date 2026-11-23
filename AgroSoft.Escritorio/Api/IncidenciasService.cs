using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class Incidencia
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public string Severidad { get; set; } = "low";
        public string Estado { get; set; } = "open";
        public int? CultivoId { get; set; }
        public string? Fecha { get; set; }
        public string? Descripcion { get; set; }
        public int? CreadoPorUsuarioId { get; set; }
    }

    public static class PermisosIncidencias
    {
        public const string Gestionar = "incidencias.gestionar";
    }

    public static class IncidenciasService
    {
        public static Task<RespuestaApi<List<Incidencia>>> ListarAsync() =>
            ApiCliente.GetAsync<List<Incidencia>>("incidencias");

        public static Task<RespuestaApi<Incidencia>> CrearAsync(object datos) =>
            ApiCliente.PostAsync<Incidencia>("incidencias", datos);

        public static Task<RespuestaApi<Incidencia>> CambiarEstadoAsync(int id, string estado) =>
            ApiCliente.PatchAsync<Incidencia>($"incidencias/{id}/estado", new { estado });

        public static Task<RespuestaApi<object>> EliminarAsync(int id) =>
            ApiCliente.DeleteAsync<object>($"incidencias/{id}");
    }
}
