using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class FichaFormacion
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public string Ficha { get; set; } = string.Empty;
        public string? FechaInicio { get; set; }
        public string? FechaFin { get; set; }
        public string Estado { get; set; } = string.Empty;
    }

    public class AprendizAvance
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string Identificacion { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string? IdFicha { get; set; }
        public int? ProgramaFormacionId { get; set; }
        public int Tareas { get; set; }
        public int Aprobadas { get; set; }
        public int Entregadas { get; set; }
        public int Vencidas { get; set; }
        public double Horas { get; set; }
        public double CostoHoras { get; set; }
        public string? UltimoIngreso { get; set; }

        public string NombreCompleto => $"{Nombre} {Apellido}".Trim();
    }

    public class ActividadDeFicha
    {
        public int ActividadId { get; set; }
        public string Actividad { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public int Aprobadas { get; set; }
        public int Total { get; set; }
    }

    public class TareaDeAprendiz
    {
        public int Id { get; set; }
        public string Estado { get; set; } = string.Empty;
        public bool Vencida { get; set; }
        public string? FechaLimite { get; set; }
        public double? HorasTrabajadas { get; set; }
        public string? ComentarioAprendiz { get; set; }
        public string? ComentarioInstructor { get; set; }
        public string? EntregadaEn { get; set; }
        public string? RevisadaEn { get; set; }
        public string? CreadoEn { get; set; }
        public ActividadResumen? Actividad { get; set; }
    }

    public static class FichasService
    {
        public static Task<RespuestaApi<List<FichaFormacion>>> ProgramasAsync() =>
            ApiCliente.GetAsync<List<FichaFormacion>>("programas-formacion");

        public static Task<RespuestaApi<List<AprendizAvance>>> AprendicesAsync() =>
            ApiCliente.GetAsync<List<AprendizAvance>>("aprendices/resumen");

        public static Task<RespuestaApi<List<ActividadDeFicha>>> ActividadesDeFichaAsync(int programaFormacionId) =>
            ApiCliente.GetAsync<List<ActividadDeFicha>>($"instructor/panel/actividades-de-ficha/{programaFormacionId}");

        public static Task<RespuestaApi<List<TareaDeAprendiz>>> TareasDeAprendizAsync(int aprendizId) =>
            ApiCliente.GetAsync<List<TareaDeAprendiz>>($"aprendices/{aprendizId}/tareas");
    }
}
