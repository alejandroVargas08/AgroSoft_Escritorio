using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class Novedad
    {
        public int Id { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string Urgencia { get; set; } = "low";
        public string Estado { get; set; } = "pendiente";
        public string Descripcion { get; set; } = string.Empty;
        public int? ActividadId { get; set; }
        public int? InsumoId { get; set; }
        public string? NombreHerramienta { get; set; }
        public string? RespuestaInstructor { get; set; }
        public string? RespondidaEn { get; set; }
        public string CreadoEn { get; set; } = string.Empty;
        public PersonaResumen? ReportadaPor { get; set; }

        public string Reportante => ReportadaPor == null
            ? "Aprendiz"
            : $"{ReportadaPor.Nombre} {ReportadaPor.Apellido}".Trim();
    }

    public class InsumoOpcion
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    public static class NovedadesService
    {
        public static Task<RespuestaApi<List<Novedad>>> MiasAsync() =>
            ApiCliente.GetAsync<List<Novedad>>("mis-novedades");

        public static Task<RespuestaApi<List<Novedad>>> BandejaAsync() =>
            ApiCliente.GetAsync<List<Novedad>>("novedades");

        public static Task<RespuestaApi<Novedad>> ReportarAsync(object datos) =>
            ApiCliente.PostAsync<Novedad>("mis-novedades", datos);

        public static Task<RespuestaApi<Novedad>> AtenderAsync(int id, string? respuesta) =>
            ApiCliente.PatchAsync<Novedad>($"novedades/{id}/atender", new { respuesta });

        public static Task<RespuestaApi<Novedad>> DescartarAsync(int id, string respuesta) =>
            ApiCliente.PatchAsync<Novedad>($"novedades/{id}/descartar", new { respuesta });

        public static Task<RespuestaApi<List<InsumoOpcion>>> InsumosAsync() =>
            ApiCliente.GetAsync<List<InsumoOpcion>>("inventario/insumos");
    }
}
