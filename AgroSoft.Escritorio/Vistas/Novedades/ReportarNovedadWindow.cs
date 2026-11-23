using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia.Controls;

namespace AgroSoft.Escritorio.Vistas.Novedades;

public class ReportarNovedadWindow : VentanaModal
{
    private readonly ComboBox cmbTipo = Opciones(UiNovedad.Tipos.Select(t => (t.Texto, (object?)t.Valor)), "problema_cultivo");
    private readonly ComboBox cmbUrgencia = Opciones(new (string, object?)[] { ("Baja", "low"), ("Media", "medium"), ("Alta", "high") }, "medium");
    private readonly ComboBox cmbInsumo;
    private readonly ComboBox cmbActividad;
    private readonly TextBox txtHerramienta = Texto("Ej: Machete, bomba de espalda...");
    private readonly TextBox txtDescripcion = Texto("Cuéntale a tu instructor qué pasó (mínimo 10 caracteres)...", multilinea: true);
    private readonly StackPanel campoInsumo;
    private readonly StackPanel campoHerramienta;
    private readonly Button btnGuardar;
    private bool guardando;

    public ReportarNovedadWindow(List<InsumoOpcion> insumos, List<ActividadResumen> actividades) : base("Reportar novedad")
    {
        var opcionesInsumo = new List<(string, object?)> { ("Selecciona un insumo", null) };
        opcionesInsumo.AddRange(insumos.OrderBy(i => i.Nombre).Select(i => (i.Nombre, (object?)i.Id)));
        cmbInsumo = Opciones(opcionesInsumo);

        var opcionesActividad = new List<(string, object?)> { ("Ninguna", null) };
        opcionesActividad.AddRange(actividades.OrderBy(a => a.Nombre).Select(a => (a.Nombre, (object?)a.Id)));
        cmbActividad = Opciones(opcionesActividad);

        campoInsumo = Campo("Insumo que se está acabando", cmbInsumo, true);
        campoHerramienta = Campo("Herramienta dañada", txtHerramienta, true);

        Cuerpo.Children.Add(DosColumnas(Campo("Tipo", cmbTipo, true), Campo("Urgencia", cmbUrgencia, true)));
        Cuerpo.Children.Add(campoInsumo);
        Cuerpo.Children.Add(campoHerramienta);
        Cuerpo.Children.Add(Campo("Tarea relacionada", cmbActividad));
        Cuerpo.Children.Add(Campo("Descripción", txtDescripcion, true));

        btnGuardar = UiDron.Btn("Reportar", "primary", Ico.Check, clic: () => _ = GuardarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnGuardar, btnCancelar));

        cmbTipo.SelectionChanged += (_, _) => ActualizarCampos();
        ActualizarCampos();
    }

    private void ActualizarCampos()
    {
        var tipo = Valor(cmbTipo) as string;
        campoInsumo.IsVisible = tipo == "insumo_bajo";
        campoHerramienta.IsVisible = tipo == "herramienta_danada";
    }

    private async Task GuardarAsync()
    {
        if (guardando) return;
        MostrarError(null);

        var tipo = Valor(cmbTipo) as string ?? "otro";
        var insumoId = Valor(cmbInsumo) as int?;
        var herramienta = txtHerramienta.Text?.Trim() ?? string.Empty;
        var descripcion = txtDescripcion.Text?.Trim() ?? string.Empty;

        if (tipo == "insumo_bajo" && insumoId == null) { MostrarError("Selecciona el insumo que se está acabando."); return; }
        if (tipo == "herramienta_danada" && herramienta.Length == 0) { MostrarError("Indica cuál es la herramienta."); return; }
        if (descripcion.Length < 10) { MostrarError("La descripción debe tener al menos 10 caracteres."); return; }
        if (descripcion.Length > 1000) { MostrarError("La descripción no puede superar los 1000 caracteres."); return; }

        guardando = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Enviando...");

        var r = await NovedadesService.ReportarAsync(new
        {
            tipo,
            urgencia = Valor(cmbUrgencia) as string ?? "medium",
            descripcion,
            actividadId = Valor(cmbActividad) as int?,
            insumoId = tipo == "insumo_bajo" ? insumoId : null,
            nombreHerramienta = tipo == "herramienta_danada" ? herramienta : null,
        });

        guardando = false;
        btnGuardar.IsEnabled = true;
        TextoBoton(btnGuardar, "Reportar");
        if (r.Ok) Close(true);
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo enviar la novedad." : r.Mensaje);
    }
}
