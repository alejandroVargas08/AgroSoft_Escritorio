using System;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia.Controls;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Programas;

public class ProgramaFormWindow : VentanaModal
{
    private readonly ProgramaSena? programa;
    private readonly TextBox txtNombre;
    private readonly TextBox txtTipo;
    private readonly TextBox txtFicha;
    private readonly CalendarDatePicker dtInicio;
    private readonly CalendarDatePicker dtFin;
    private readonly ComboBox cmbEstado;
    private readonly Button btnGuardar;
    private bool guardando;

    public ProgramaFormWindow(ProgramaSena? programa) : base(programa == null ? "Nuevo programa" : "Editar programa")
    {
        this.programa = programa;
        Width = 560;

        txtNombre = Texto("Ej: Tecnólogo en Gestión de Empresas Agropecuarias", programa?.Nombre);
        txtTipo = Texto("Ej: Tecnólogo, Técnico", programa?.Tipo);
        txtFicha = Texto("Número de ficha", programa?.Ficha);
        dtInicio = Fecha(UiPrograma.Parsear(programa?.FechaInicio) ?? DateTime.Today);
        dtFin = Fecha(UiPrograma.Parsear(programa?.FechaFin));
        cmbEstado = Opciones(
            new[] { "activo", "inactivo", "finalizado" }.Select(e => (UiPrograma.EtiquetaEstado(e), (object?)e)),
            programa?.Estado ?? "activo");

        Cuerpo.Children.Add(Campo("Nombre del programa", txtNombre, true));
        Cuerpo.Children.Add(DosColumnas(Campo("Tipo", txtTipo, true), Campo("Ficha", txtFicha, true)));
        Cuerpo.Children.Add(DosColumnas(Campo("Fecha de inicio", dtInicio, true), Campo("Fecha de fin", dtFin, true)));
        Cuerpo.Children.Add(Campo("Estado", cmbEstado));

        if (programa != null)
        {
            Cuerpo.Children.Add(UiDron.T("Aprendices activos", 14, UiDron.Texto, FontWeight.SemiBold));
            Cuerpo.Children.Add(UiDron.T(programa.TotalAprendices.ToString(), 14, UiDron.Muted));

            Cuerpo.Children.Add(UiDron.T("Instructores a cargo", 14, UiDron.Texto, FontWeight.SemiBold));
            Cuerpo.Children.Add(UiDron.T(
                programa.Instructores.Count == 0
                    ? "Sin instructores asignados."
                    : string.Join(", ", programa.Instructores.Select(i => i.NombreCompleto)),
                14, UiDron.Muted));
        }

        btnGuardar = UiDron.Btn(programa == null ? "Crear programa" : "Guardar cambios", "primary", Ico.Check, clic: () => _ = GuardarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnGuardar, btnCancelar));
    }

    private async Task GuardarAsync()
    {
        if (guardando) return;
        MostrarError(null);

        var nombre = txtNombre.Text?.Trim() ?? string.Empty;
        var tipo = txtTipo.Text?.Trim() ?? string.Empty;
        var ficha = txtFicha.Text?.Trim() ?? string.Empty;
        var inicio = dtInicio.SelectedDate;
        var fin = dtFin.SelectedDate;

        if (nombre.Length == 0) { MostrarError("El nombre del programa es obligatorio."); return; }
        if (nombre.Length > 150) { MostrarError("El nombre no puede superar los 150 caracteres."); return; }
        if (tipo.Length == 0) { MostrarError("El tipo de programa es obligatorio."); return; }
        if (tipo.Length > 50) { MostrarError("El tipo no puede superar los 50 caracteres."); return; }
        if (ficha.Length == 0) { MostrarError("El número de ficha es obligatorio."); return; }
        if (ficha.Length > 20) { MostrarError("La ficha no puede superar los 20 caracteres."); return; }
        if (inicio == null || fin == null) { MostrarError("Selecciona las fechas de inicio y fin."); return; }
        if (fin < inicio) { MostrarError("La fecha de fin no puede ser anterior a la de inicio."); return; }

        var datos = new
        {
            nombre,
            tipo,
            ficha,
            fechaInicio = inicio.Value.ToString("yyyy-MM-dd"),
            fechaFin = fin.Value.ToString("yyyy-MM-dd"),
            estado = Valor(cmbEstado) as string ?? "activo",
        };

        guardando = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Guardando...");

        var r = programa == null
            ? await ProgramasService.CrearAsync(datos)
            : await ProgramasService.ActualizarAsync(programa.Id, datos);

        guardando = false;
        btnGuardar.IsEnabled = true;
        TextoBoton(btnGuardar, programa == null ? "Crear programa" : "Guardar cambios");

        if (r.Ok) Close(true);
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo guardar el programa." : r.Mensaje);
    }
}
