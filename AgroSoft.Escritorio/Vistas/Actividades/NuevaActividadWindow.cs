using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia.Controls;

namespace AgroSoft.Escritorio.Vistas.Actividades;

public class NuevaActividadWindow : VentanaModal
{
    private readonly List<Cultivo> cultivos;
    private readonly TextBox txtNombre = Texto("Ej: Riego de la mañana");
    private readonly ComboBox cmbTipo = Opciones(UiActividad.Tipos.Select(t => (t, (object?)t)), "Siembra");
    private readonly TextBox txtSubtipo = Texto("Subtipo (opcional)");
    private readonly ComboBox cmbCultivo;
    private readonly CalendarDatePicker dtFecha = Fecha(DateTime.Today);
    private readonly TextBox txtHoras = Texto("0", "0");
    private readonly TextBox txtPrecioHora = Texto("0", "0");
    private readonly TextBox txtPlantas = Texto("Opcional");
    private readonly TextBox txtDescripcion = Texto("Descripción (opcional)", multilinea: true);
    private readonly TextBlock lblCosto = UiDron.T("Mano de obra: $ 0", 12, UiDron.Muted);
    private readonly Button btnGuardar;
    private bool guardando;

    public NuevaActividadWindow(List<Cultivo> todos) : base("Nueva actividad")
    {
        cultivos = todos.Where(c => c.Estado == "activo").OrderBy(c => c.NombreCultivo).ToList();
        cmbCultivo = Opciones(cultivos.Select(c => (c.NombreCultivo, (object?)c.Id)));

        if (cultivos.Count == 0)
        {
            Cuerpo.Children.Add(UiDron.Aviso("No hay cultivos activos. Crea un cultivo antes de registrar actividades.", "error"));
        }

        txtHoras.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) ActualizarCosto(); };
        txtPrecioHora.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) ActualizarCosto(); };

        Cuerpo.Children.Add(Campo("Nombre", txtNombre, true));
        Cuerpo.Children.Add(DosColumnas(Campo("Tipo", cmbTipo, true), Campo("Subtipo", txtSubtipo)));
        Cuerpo.Children.Add(Campo("Cultivo", cmbCultivo, true));
        Cuerpo.Children.Add(DosColumnas(Campo("Fecha", dtFecha, true), Campo("Cantidad de plantas", txtPlantas)));
        Cuerpo.Children.Add(DosColumnas(Campo("Horas estimadas", txtHoras, true), Campo("Precio por hora ($)", txtPrecioHora, true)));
        Cuerpo.Children.Add(lblCosto);
        Cuerpo.Children.Add(Campo("Descripción", txtDescripcion));

        btnGuardar = UiDron.Btn("Guardar", "primary", Ico.Check, clic: () => _ = GuardarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnGuardar, btnCancelar));
    }

    private void ActualizarCosto()
    {
        var horas = Numero(txtHoras.Text) ?? 0;
        var precio = Numero(txtPrecioHora.Text) ?? 0;
        lblCosto.Text = $"Mano de obra: {UiCultivo.Pesos(horas * precio)}";
    }

    private async Task GuardarAsync()
    {
        if (guardando) return;
        MostrarError(null);

        var nombre = txtNombre.Text?.Trim() ?? string.Empty;
        var tipo = Valor(cmbTipo) as string ?? "Otro";
        var cultivoId = Valor(cmbCultivo) as int?;
        var fecha = dtFecha.SelectedDate;
        var horas = Numero(txtHoras.Text);
        var precio = Numero(txtPrecioHora.Text);
        var plantas = Numero(txtPlantas.Text);
        var subtipo = txtSubtipo.Text?.Trim();
        var descripcion = txtDescripcion.Text?.Trim();

        if (nombre.Length == 0) { MostrarError("Escribe el nombre de la actividad."); return; }
        if (cultivoId == null) { MostrarError("Elige el cultivo."); return; }
        if (fecha == null) { MostrarError("Elige la fecha."); return; }
        if (horas is null or < 0 || precio is null or < 0) { MostrarError("Horas y precio por hora deben ser números desde 0."); return; }
        if (plantas != null && (plantas < 0 || plantas != Math.Floor(plantas.Value))) { MostrarError("La cantidad de plantas debe ser un entero."); return; }

        var cultivo = cultivos.First(c => c.Id == cultivoId);

        guardando = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Guardando...");

        var r = await ActividadesService.CrearAsync(new
        {
            nombre,
            tipo,
            subtipo = string.IsNullOrEmpty(subtipo) ? null : subtipo,
            loteId = cultivo.LoteId,
            subLoteId = cultivo.SubLoteId,
            cultivoId = cultivo.Id,
            fecha = fecha.Value.ToString("yyyy-MM-dd"),
            horasActividad = horas.Value,
            precioHoraActividad = precio.Value,
            descripcion = string.IsNullOrEmpty(descripcion) ? null : descripcion,
            cantidadPlantas = plantas == null ? (int?)null : (int)plantas.Value,
        });

        guardando = false;
        btnGuardar.IsEnabled = true;
        TextoBoton(btnGuardar, "Guardar");
        if (r.Ok) Close(true);
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo guardar la actividad." : r.Mensaje);
    }
}
