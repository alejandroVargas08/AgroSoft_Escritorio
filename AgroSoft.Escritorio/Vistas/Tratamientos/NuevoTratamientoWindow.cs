using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia.Controls;
using AgroSoft.Escritorio.Vistas.Cultivos;

namespace AgroSoft.Escritorio.Vistas.Tratamientos;

public class NuevoTratamientoWindow : VentanaModal
{
    private readonly ComboBox cmbIncidencia;
    private readonly TextBox txtProducto = Texto("Ej: Aceite de neem");
    private readonly TextBox txtDosis = Texto("Ej: 20 ml por litro de agua");
    private readonly CalendarDatePicker dtFecha = Fecha(DateTime.Today);
    private readonly TextBox txtCosto = Texto("0");
    private readonly TextBox txtNotas = Texto("Forma de aplicación, observaciones...", multilinea: true);
    private readonly Button btnGuardar;
    private bool guardando;

    public NuevoTratamientoWindow(List<Incidencia> incidencias, int? incidenciaInicial) : base("Nuevo tratamiento")
    {
        var opciones = new List<(string, object?)> { ("Sin incidencia asociada", null) };
        opciones.AddRange(incidencias
            .Where(i => i.Estado != "resolved" || i.Id == incidenciaInicial)
            .OrderBy(i => i.Titulo)
            .Select(i => (i.Titulo, (object?)i.Id)));
        cmbIncidencia = Opciones(opciones, incidenciaInicial);

        Cuerpo.Children.Add(Campo("Incidencia", cmbIncidencia));
        Cuerpo.Children.Add(Campo("Producto", txtProducto, true));
        Cuerpo.Children.Add(DosColumnas(Campo("Dosis", txtDosis), Campo("Costo (COP)", txtCosto)));
        Cuerpo.Children.Add(Campo("Fecha de aplicación", dtFecha));
        Cuerpo.Children.Add(Campo("Notas", txtNotas));

        btnGuardar = UiDron.Btn("Guardar", "primary", Ico.Check, clic: () => _ = GuardarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnGuardar, btnCancelar));
    }

    private static bool LeerCosto(string? texto, out double costo)
    {
        costo = 0;
        var limpio = (texto ?? string.Empty).Replace("$", string.Empty).Replace(" ", string.Empty).Trim();
        if (limpio.Length == 0) return true;
        limpio = limpio.Replace(".", string.Empty).Replace(",", ".");
        return double.TryParse(limpio, NumberStyles.Float, CultureInfo.InvariantCulture, out costo) && costo >= 0;
    }

    private async Task GuardarAsync()
    {
        if (guardando) return;
        MostrarError(null);

        var producto = txtProducto.Text?.Trim() ?? string.Empty;
        var dosis = txtDosis.Text?.Trim();
        var notas = txtNotas.Text?.Trim();
        if (producto.Length == 0) { MostrarError("El producto es obligatorio."); return; }
        if (!LeerCosto(txtCosto.Text, out var costo)) { MostrarError("El costo debe ser un número igual o mayor a 0."); return; }

        guardando = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Guardando...");

        var r = await TratamientosService.CrearAsync(new
        {
            incidenciaId = Valor(cmbIncidencia) as int?,
            producto,
            dosis = string.IsNullOrEmpty(dosis) ? null : dosis,
            fecha = dtFecha.SelectedDate?.ToString("yyyy-MM-dd"),
            costo,
            notas = string.IsNullOrEmpty(notas) ? null : notas,
        });

        guardando = false;
        btnGuardar.IsEnabled = true;
        TextoBoton(btnGuardar, "Guardar");
        if (r.Ok) Close(true);
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo guardar el tratamiento." : r.Mensaje);
    }
}
