using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Tratamientos;

public class TratamientoDetalleWindow : VentanaModal
{
    private readonly Tratamiento tratamiento;
    private Button? btnEliminar;
    private bool confirmando;
    private bool trabajando;

    public TratamientoDetalleWindow(Tratamiento tratamiento, string incidencia, bool puedeGestionar) : base(tratamiento.Producto)
    {
        this.tratamiento = tratamiento;

        Cuerpo.Children.Add(UiTratamiento.Estado(tratamiento.Estado));

        Cuerpo.Children.Add(UiDron.Rejilla(2, 8, new Control[]
        {
            UiDron.Dato("Incidencia", incidencia),
            UiDron.Dato("Dosis", string.IsNullOrWhiteSpace(tratamiento.Dosis) ? "—" : tratamiento.Dosis),
            UiDron.Dato("Fecha", UiCultivo.Fecha(tratamiento.Fecha)),
            UiDron.Dato("Costo", UiTratamiento.Moneda(tratamiento.Costo)),
        }));

        Cuerpo.Children.Add(UiDron.T("Notas", 14, UiDron.Texto, FontWeight.SemiBold));
        Cuerpo.Children.Add(UiDron.T(
            string.IsNullOrWhiteSpace(tratamiento.Notas) ? "Sin notas." : tratamiento.Notas, 14, UiDron.Muted));

        if (!puedeGestionar) return;

        var aplicado = tratamiento.Estado == "applied";
        var btnEstado = aplicado
            ? UiDron.Btn("Volver a programado", "ghost", Ico.Calendario, true, () => _ = CambiarEstadoAsync("scheduled"))
            : UiDron.Btn("Marcar como aplicado", "primary", Ico.CheckCirculo, true, () => _ = CambiarEstadoAsync("applied"));
        btnEstado.HorizontalAlignment = HorizontalAlignment.Left;
        btnEstado.Margin = new Thickness(0, 8, 0, 0);
        Cuerpo.Children.Add(btnEstado);

        btnEliminar = UiDron.Btn("Eliminar tratamiento", "rojo", Ico.Basura, true, () => _ = EliminarAsync());
        btnEliminar.HorizontalAlignment = HorizontalAlignment.Left;
        Cuerpo.Children.Add(btnEliminar);
    }

    private async Task CambiarEstadoAsync(string estado)
    {
        if (trabajando) return;
        MostrarError(null);
        trabajando = true;
        var r = await TratamientosService.CambiarEstadoAsync(tratamiento.Id, estado);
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
        var r = await TratamientosService.EliminarAsync(tratamiento.Id);
        trabajando = false;
        btnEliminar.IsEnabled = true;
        if (r.Ok)
        {
            Close();
            return;
        }
        confirmando = false;
        TextoBoton(btnEliminar, "Eliminar tratamiento");
        MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo eliminar el tratamiento." : r.Mensaje);
    }
}
