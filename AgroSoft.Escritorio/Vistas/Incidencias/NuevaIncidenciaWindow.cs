using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia.Controls;

namespace AgroSoft.Escritorio.Vistas.Incidencias;

public class NuevaIncidenciaWindow : VentanaModal
{
    private readonly TextBox txtTitulo = Texto("Ej: Pulgones en hojas jóvenes");
    private readonly ComboBox cmbTipo = Opciones(UiIncidencia.Tipos.Select(t => (t, (object?)t)), "Plaga");
    private readonly ComboBox cmbSeveridad = Opciones(new (string, object?)[] { ("Baja", "low"), ("Media", "medium"), ("Alta", "high") }, "medium");
    private readonly ComboBox cmbCultivo;
    private readonly CalendarDatePicker dtFecha = Fecha(DateTime.Today);
    private readonly TextBox txtDescripcion = Texto("Describe lo que observas: síntomas, zona afectada, cantidad...", multilinea: true);
    private readonly Button btnGuardar;
    private bool guardando;

    public NuevaIncidenciaWindow(List<Cultivo> cultivos) : base("Reportar incidencia")
    {
        var opciones = new List<(string, object?)> { ("Sin cultivo asociado", null) };
        opciones.AddRange(cultivos.OrderBy(c => c.NombreCultivo).Select(c => (c.NombreCultivo, (object?)c.Id)));
        cmbCultivo = Opciones(opciones);

        Cuerpo.Children.Add(Campo("Título", txtTitulo, true));
        Cuerpo.Children.Add(DosColumnas(Campo("Tipo", cmbTipo, true), Campo("Severidad", cmbSeveridad, true)));
        Cuerpo.Children.Add(DosColumnas(Campo("Cultivo", cmbCultivo), Campo("Fecha", dtFecha)));
        Cuerpo.Children.Add(Campo("Descripción", txtDescripcion));

        btnGuardar = UiDron.Btn("Reportar", "primary", Ico.Check, clic: () => _ = GuardarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnGuardar, btnCancelar));
    }

    private async Task GuardarAsync()
    {
        if (guardando) return;
        MostrarError(null);

        var titulo = txtTitulo.Text?.Trim() ?? string.Empty;
        var descripcion = txtDescripcion.Text?.Trim();
        if (titulo.Length < 3) { MostrarError("El título debe tener al menos 3 caracteres."); return; }

        guardando = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Guardando...");

        var r = await IncidenciasService.CrearAsync(new
        {
            titulo,
            tipo = Valor(cmbTipo) as string ?? "Otro",
            severidad = Valor(cmbSeveridad) as string ?? "medium",
            cultivoId = Valor(cmbCultivo) as int?,
            fecha = dtFecha.SelectedDate?.ToString("yyyy-MM-dd"),
            descripcion = string.IsNullOrEmpty(descripcion) ? null : descripcion,
        });

        guardando = false;
        btnGuardar.IsEnabled = true;
        TextoBoton(btnGuardar, "Reportar");
        if (r.Ok) Close(true);
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo reportar la incidencia." : r.Mensaje);
    }
}
