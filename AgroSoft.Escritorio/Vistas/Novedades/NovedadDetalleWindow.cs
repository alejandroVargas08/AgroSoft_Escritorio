using System.Collections.Generic;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Incidencias;
using AgroSoft.Escritorio.Vistas.Inicio;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Novedades;

public class NovedadDetalleWindow : VentanaModal
{
    private readonly Novedad novedad;
    private readonly TextBox txtRespuesta = Texto("Escribe una respuesta para el aprendiz...", multilinea: true);
    private bool trabajando;

    public NovedadDetalleWindow(Novedad novedad, string? referencia, bool mostrarAutor, bool puedeResolver) : base(UiNovedad.EtiquetaTipo(novedad.Tipo))
    {
        this.novedad = novedad;

        Cuerpo.Children.Add(UiDron.Fila(8, UiIncidencia.Severidad(novedad.Urgencia), UiNovedad.Estado(novedad.Estado)));

        var datos = new List<Control>
        {
            UiDron.Dato("Tipo", UiNovedad.EtiquetaTipo(novedad.Tipo)),
            UiDron.Dato("Reportada", UiInicio.HaceCuanto(novedad.CreadoEn)),
        };
        if (mostrarAutor) datos.Add(UiDron.Dato("Aprendiz", novedad.Reportante));
        if (!string.IsNullOrWhiteSpace(referencia)) datos.Add(UiDron.Dato("Referencia", referencia));
        Cuerpo.Children.Add(UiDron.Rejilla(2, 8, datos));

        Cuerpo.Children.Add(UiDron.T("Descripción", 14, UiDron.Texto, FontWeight.SemiBold));
        Cuerpo.Children.Add(UiDron.T(novedad.Descripcion, 14, UiDron.Muted));

        if (!string.IsNullOrWhiteSpace(novedad.RespuestaInstructor))
        {
            Cuerpo.Children.Add(UiDron.T("Respuesta del instructor", 14, UiDron.Texto, FontWeight.SemiBold));
            Cuerpo.Children.Add(UiDron.T(novedad.RespuestaInstructor, 14, UiDron.Muted));
        }

        if (!puedeResolver || novedad.Estado != "pendiente") return;

        Cuerpo.Children.Add(Campo("Respuesta para el aprendiz", txtRespuesta));
        var nota = UiDron.T("Es opcional al atender, pero obligatoria al descartar.", 12, UiDron.Muted);
        Cuerpo.Children.Add(nota);

        var fila = new WrapPanel { ItemSpacing = 8, LineSpacing = 8, Margin = new Thickness(0, 4, 0, 0) };
        fila.Children.Add(UiDron.Btn("Marcar como atendida", "primary", Ico.CheckCirculo, true, () => _ = ResolverAsync(true)));
        fila.Children.Add(UiDron.Btn("Descartar", "rojo", Ico.Basura, true, () => _ = ResolverAsync(false)));
        Cuerpo.Children.Add(fila);
    }

    private async Task ResolverAsync(bool atender)
    {
        if (trabajando) return;
        MostrarError(null);

        var respuesta = txtRespuesta.Text?.Trim() ?? string.Empty;
        if (!atender && respuesta.Length < 3)
        {
            MostrarError("Escribe el motivo del descarte (mínimo 3 caracteres) para que el aprendiz lo sepa.");
            return;
        }

        trabajando = true;
        var r = atender
            ? await NovedadesService.AtenderAsync(novedad.Id, respuesta.Length == 0 ? null : respuesta)
            : await NovedadesService.DescartarAsync(novedad.Id, respuesta);
        trabajando = false;

        if (r.Ok) Close();
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo actualizar la novedad." : r.Mensaje);
    }
}
