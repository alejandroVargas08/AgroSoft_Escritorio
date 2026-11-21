using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Inicio;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Actividades;

public class ActividadDetalleWindow : VentanaModal
{
    private readonly Actividad actividad;
    private readonly bool puedeGestionar;
    private readonly bool puedeAsignar;
    private readonly StackPanel zonaAsignaciones = new() { Spacing = 12 };
    private Button? btnEliminar;
    private bool confirmando;
    private bool trabajando;

    public ActividadDetalleWindow(Actividad actividad, string cultivo, string lote, bool puedeGestionar, bool puedeAsignar)
        : base(string.IsNullOrWhiteSpace(actividad.Nombre) ? actividad.Tipo : actividad.Nombre)
    {
        this.actividad = actividad;
        this.puedeGestionar = puedeGestionar;
        this.puedeAsignar = puedeAsignar;
        Width = 680;

        var estado = UiActividad.Estado(actividad.Estado);
        Cuerpo.Children.Add(estado);

        var datos = new List<Control>
        {
            UiDron.Dato("Tipo", string.IsNullOrWhiteSpace(actividad.Subtipo) ? actividad.Tipo : $"{actividad.Tipo} · {actividad.Subtipo}"),
            UiDron.Dato("Cultivo", cultivo),
            UiDron.Dato("Lote", lote),
            UiDron.Dato("Fecha", UiCultivo.Fecha(actividad.Fecha)),
            UiDron.Dato("Horas", $"{UiCultivo.Numero(actividad.HorasActividad, 1)} h"),
            UiDron.Dato("Precio por hora", UiCultivo.Pesos(actividad.PrecioHoraActividad)),
            UiDron.Dato("Mano de obra", UiCultivo.Pesos(actividad.CostoManoObra)),
        };
        if (actividad.CantidadPlantas is int plantas) datos.Add(UiDron.Dato("Plantas", UiCultivo.Numero(plantas)));
        if (actividad.KgRecolectados is double kg) datos.Add(UiDron.Dato("Cosechado", $"{UiCultivo.Numero(kg, 2)} kg"));
        Cuerpo.Children.Add(UiDron.Rejilla(3, 8, datos));

        if (!string.IsNullOrWhiteSpace(actividad.Descripcion))
        {
            Cuerpo.Children.Add(UiDron.T(actividad.Descripcion, 14, UiDron.Muted));
        }

        if (puedeGestionar) AgregarTransiciones();

        var titulo = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        titulo.Children.Add(UiDron.T("Aprendices asignados", 14, UiDron.Texto, FontWeight.SemiBold));
        var activa = actividad.Estado is "Pendiente" or "En_progreso";
        if (puedeAsignar && activa)
        {
            var asignar = UiDron.Btn("Asignar aprendices", "primary", Ico.Mas, true, () => _ = AsignarAsync());
            Grid.SetColumn(asignar, 1);
            titulo.Children.Add(asignar);
        }
        Cuerpo.Children.Add(titulo);

        zonaAsignaciones.Children.Add(UiDron.T("Cargando asignaciones...", 12, UiDron.Muted));
        Cuerpo.Children.Add(zonaAsignaciones);

        if (puedeGestionar)
        {
            btnEliminar = UiDron.Btn("Eliminar actividad", "rojo", Ico.Basura, true, () => _ = EliminarAsync());
            btnEliminar.HorizontalAlignment = HorizontalAlignment.Left;
            Cuerpo.Children.Add(btnEliminar);
        }

        _ = CargarAsignacionesAsync();
    }

    private void AgregarTransiciones()
    {
        var botones = new List<Control>();
        switch (actividad.Estado)
        {
            case "Pendiente":
                botones.Add(UiDron.Btn("Iniciar", "primary", Ico.Play, true, () => _ = CambiarEstadoAsync("En_progreso")));
                botones.Add(UiDron.Btn("Cancelar actividad", "rojo", Ico.XCirculo, true, () => _ = CambiarEstadoAsync("Cancelada")));
                break;
            case "En_progreso":
                botones.Add(UiDron.Btn("Finalizar", "primary", Ico.CheckCirculo, true, () => _ = CambiarEstadoAsync("Finalizada")));
                botones.Add(UiDron.Btn("Cancelar actividad", "rojo", Ico.XCirculo, true, () => _ = CambiarEstadoAsync("Cancelada")));
                break;
        }
        if (botones.Count == 0) return;
        var fila = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 };
        foreach (var b in botones) fila.Children.Add(b);
        Cuerpo.Children.Add(fila);
    }

    private async Task CambiarEstadoAsync(string nuevo)
    {
        if (trabajando) return;
        MostrarError(null);
        trabajando = true;
        var r = await ActividadesService.CambiarEstadoAsync(actividad.Id, nuevo);
        trabajando = false;
        if (r.Ok) Close();
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo cambiar el estado." : r.Mensaje);
    }

    private async Task AsignarAsync()
    {
        await new AsignarAprendicesWindow(actividad.Id).ShowDialog(this);
        await CargarAsignacionesAsync();
    }

    private async Task QuitarAsync(TareaAsignada asignacion)
    {
        if (trabajando) return;
        MostrarError(null);
        trabajando = true;
        var r = await ActividadesService.QuitarAsignacionAsync(actividad.Id, asignacion.Id);
        trabajando = false;
        if (!r.Ok) MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo quitar la asignación." : r.Mensaje);
        await CargarAsignacionesAsync();
    }

    private async Task CargarAsignacionesAsync()
    {
        var r = await ActividadesService.AsignacionesAsync(actividad.Id);
        zonaAsignaciones.Children.Clear();

        if (!r.Ok)
        {
            zonaAsignaciones.Children.Add(UiDron.T(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron cargar las asignaciones." : r.Mensaje, 12, "#DC2626"));
            return;
        }

        var asignaciones = (r.Dato ?? new List<TareaAsignada>()).OrderBy(a => a.NombreAprendiz).ToList();
        if (asignaciones.Count == 0)
        {
            zonaAsignaciones.Children.Add(UiDron.T("Esta actividad aún no tiene aprendices asignados.", 12, UiDron.Muted));
            return;
        }

        var filas = asignaciones.Select(a => new Control[]
        {
            UiCultivo.Celda(a.NombreAprendiz, UiDron.Texto, FontWeight.SemiBold),
            UiInicio.EstadoTarea(a.Estado),
            UiCultivo.Celda(UiCultivo.Fecha(a.FechaLimite), a.Vencida ? "#B91C1C" : UiDron.Muted, a.Vencida ? FontWeight.Bold : null),
            UiCultivo.Celda(a.HorasTrabajadas is double h ? $"{UiCultivo.Numero(h, 1)} h" : "—"),
            puedeAsignar && a.Estado != "APROBADA"
                ? UiDron.Btn("Quitar", "rojo", null, true, () => _ = QuitarAsync(a))
                : new StackPanel(),
        }).ToList();

        zonaAsignaciones.Children.Add(UiCultivo.Tabla(
            new[] { "Aprendiz", "Estado", "Fecha límite", "Horas", string.Empty }, "*,Auto,Auto,Auto,Auto", filas, relleno: 10));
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
        var r = await ActividadesService.EliminarAsync(actividad.Id);
        trabajando = false;
        btnEliminar.IsEnabled = true;
        if (r.Ok)
        {
            Close();
            return;
        }
        confirmando = false;
        TextoBoton(btnEliminar, "Eliminar actividad");
        MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo eliminar la actividad." : r.Mensaje);
    }
}
