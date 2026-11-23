using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class InstructorFicha
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;

        public string NombreCompleto => $"{Nombre} {Apellido}".Trim();
    }

    public class ProgramaSena
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public string Ficha { get; set; } = string.Empty;
        public string? FechaInicio { get; set; }
        public string? FechaFin { get; set; }
        public string Estado { get; set; } = "activo";
        public List<InstructorFicha> Instructores { get; set; } = new();
        public int TotalAprendices { get; set; }
    }

    public static class ProgramasService
    {
        public static Task<RespuestaApi<List<ProgramaSena>>> ResumenAsync() =>
            ApiCliente.GetAsync<List<ProgramaSena>>("programas-formacion/resumen");

        public static Task<RespuestaApi<ProgramaSena>> CrearAsync(object datos) =>
            ApiCliente.PostAsync<ProgramaSena>("programas-formacion", datos);

        public static Task<RespuestaApi<ProgramaSena>> ActualizarAsync(int id, object datos) =>
            ApiCliente.PatchAsync<ProgramaSena>($"programas-formacion/{id}", datos);
    }
}
