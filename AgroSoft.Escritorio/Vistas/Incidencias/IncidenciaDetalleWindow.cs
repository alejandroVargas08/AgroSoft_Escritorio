using System.Collections.Generic;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Incidencias;

public class IncidenciaDetalleWindow : VentanaModal
{
    private readonly Incidencia incidencia;
    private Button? btnEliminar;
    private bool confirmando;
    private bool trabajando;

    public IncidenciaDetalleWindow(Incidencia incidencia, string cultivo, bool puedeGestionar) : base(incidencia.Titulo)
    {
        this.incidencia = incidencia;

        Cuerpo.Children.Add(UiDron.Fila(8, UiIncidencia.Severidad(incidencia.Severidad), UiIncidencia.Estado(incidencia.Estado)));

        Cuerpo.Children.Add(UiDron.Rejilla(3, 8, new Control[]
        {
            UiDron.Dato("Tipo", incidencia.Tipo),
            UiDron.Dato("Cultivo", cultivo),
            UiDron.Dato("Fecha", UiCultivo.Fecha(incidencia.Fecha)),
        }));

        Cuerpo.Children.Add(UiDron.T("Descripción", 14, UiDron.Texto, FontWeight.SemiBold));
        Cuerpo.Children.Add(UiDron.T(
            string.IsNullOrWhiteSpace(incidencia.Descripcion) ? "Sin descripción." : incidencia.Descripcion, 14, UiDron.Muted));

        if (!puedeGestionar) return;

        Cuerpo.Children.Add(UiDron.T("Cambiar estado", 14, UiDron.Texto, FontWeight.SemiBold));
        var fila = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 };
        if (incidencia.Estado != "open")
            fila.Children.Add(UiDron.Btn("Marcar como abierta", "ghost", Ico.Alerta, true, () => _ = CambiarEstadoAsync("open")));
        if (incidencia.Estado != "in_treatment")
            fila.Children.Add(UiDron.Btn("Pasar a tratamiento", "primary", Ico.Play, true, () => _ = CambiarEstadoAsync("in_treatment")));
        if (incidencia.Estado != "resolved")
            fila.Children.Add(UiDron.Btn("Marcar como resuelta", "primary", Ico.CheckCirculo, true, () => _ = CambiarEstadoAsync("resolved")));
        Cuerpo.Children.Add(fila);

        btnEliminar = UiDron.Btn("Eliminar incidencia", "rojo", Ico.Basura, true, () => _ = EliminarAsync());
        btnEliminar.HorizontalAlignment = HorizontalAlignment.Left;
        btnEliminar.Margin = new Thickness(0, 8, 0, 0);
        Cuerpo.Children.Add(btnEliminar);
    }

    private async Task CambiarEstadoAsync(string estado)
    {
        if (trabajando) return;
        MostrarError(null);
        trabajando = true;
        var r = await IncidenciasService.CambiarEstadoAsync(incidencia.Id, estado);
        trabajando = false;
        if (r.Ok) Close();
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo cambiar el estado." : r.Mensaje);
    }

    private async Task EliminarAsync()
    {
        if (trabajando || btnEliminar == null) return;
        if (!confirmando)
        {
            confirmando = true;
            TextoBoton(btnEliminar, "Confirmar eliminación");
            return;
        }

        trabajando = true;
        btnEliminar.IsEnabled = false;
        var r = await IncidenciasService.EliminarAsync(incidencia.Id);
        trabajando = false;
        btnEliminar.IsEnabled = true;
        if (r.Ok)
        {
            Close();
            return;
        }
        confirmando = false;
        TextoBoton(btnEliminar, "Eliminar incidencia");
        MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo eliminar la incidencia." : r.Mensaje);
    }
}
