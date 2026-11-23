using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class Tratamiento
    {
        public int Id { get; set; }
        public int? IncidenciaId { get; set; }
        public string Producto { get; set; } = string.Empty;
        public string? Dosis { get; set; }
        public string? Fecha { get; set; }
        public double Costo { get; set; }
        public string? Notas { get; set; }
        public string Estado { get; set; } = "scheduled";
        public int? CreadoPorUsuarioId { get; set; }
    }

    public static class TratamientosService
    {
        public static Task<RespuestaApi<List<Tratamiento>>> ListarAsync(int? incidenciaId = null) =>
            ApiCliente.GetAsync<List<Tratamiento>>(incidenciaId is int id ? $"tratamientos?incidenciaId={id}" : "tratamientos");

        public static Task<RespuestaApi<Tratamiento>> CrearAsync(object datos) =>
            ApiCliente.PostAsync<Tratamiento>("tratamientos", datos);

        public static Task<RespuestaApi<Tratamiento>> CambiarEstadoAsync(int id, string estado) =>
            ApiCliente.PatchAsync<Tratamiento>($"tratamientos/{id}/estado", new { estado });

        public static Task<RespuestaApi<object>> EliminarAsync(int id) =>
            ApiCliente.DeleteAsync<object>($"tratamientos/{id}");
    }
}
