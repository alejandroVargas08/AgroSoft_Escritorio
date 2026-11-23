using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Wiki;

public class EpaFormWindow : VentanaModal
{
    private readonly EpaWiki? epa;
    private readonly TextBox txtNombre;
    private readonly ComboBox cmbTipo;
    private readonly TextBox txtDescripcion;
    private readonly TextBox txtSintomas;
    private readonly TextBox txtManejo;
    private readonly TextBox txtTemporadas;
    private readonly TextBox txtEtiquetas;
    private readonly TextBox txtNotas;
    private readonly CheckBox[] meses = new CheckBox[12];
    private readonly Button btnGuardar;
    private bool guardando;

    public EpaFormWindow(EpaWiki? epa) : base(epa == null ? "Nueva EPA" : "Editar EPA")
    {
        this.epa = epa;
        Width = 700;

        txtNombre = Texto("Ej: Roya del café", epa?.Nombre);
        cmbTipo = Opciones(UiEpa.Tipos.Select(t => (UiEpa.Etiqueta(t), (object?)t)), epa?.TipoEpa ?? "ENFERMEDAD");
        txtDescripcion = Texto("Qué es y cómo se reconoce en términos generales...", epa?.Descripcion, true);
        txtSintomas = Texto("Síntomas visibles en la planta...", epa?.Sintomas, true);
        txtManejo = Texto("Prácticas de manejo, control y prevención...", epa?.ManejoYControl, true);
        txtTemporadas = Texto("Ej: lluvias, primer semestre", epa == null ? null : string.Join(", ", UiEpa.Temporadas(epa)));
        txtEtiquetas = Texto("Ej: hongo, café, hoja", epa == null ? null : string.Join(", ", UiEpa.Etiquetas(epa)));
        txtNotas = Texto("Observaciones sobre cuándo y por qué aparece...", epa?.NotasEstacionalidad, true);

        Cuerpo.Children.Add(DosColumnas(Campo("Nombre", txtNombre, true), Campo("Tipo", cmbTipo, true)));
        Cuerpo.Children.Add(Campo("Descripción", txtDescripcion, true));
        Cuerpo.Children.Add(Campo("Síntomas", txtSintomas, true));
        Cuerpo.Children.Add(Campo("Manejo y control", txtManejo, true));

        var actuales = epa == null ? new List<int>() : UiEpa.Meses(epa);
        var panelMeses = new WrapPanel { ItemSpacing = 12, LineSpacing = 4 };
        for (var i = 0; i < 12; i++)
        {
            meses[i] = new CheckBox { Content = UiEpa.NombresMes[i], IsChecked = actuales.Contains(i + 1) };
            panelMeses.Children.Add(meses[i]);
        }
        Cuerpo.Children.Add(Campo("Meses más probables", panelMeses));

        Cuerpo.Children.Add(DosColumnas(Campo("Temporadas (separadas por coma)", txtTemporadas), Campo("Etiquetas (separadas por coma)", txtEtiquetas)));
        Cuerpo.Children.Add(Campo("Notas de estacionalidad", txtNotas));

        if (epa != null)
        {
            Cuerpo.Children.Add(UiDron.T("Las fotos de la ficha se conservan tal como están; desde el escritorio no se pueden subir ni cambiar.", 12, UiDron.Muted));
        }

        btnGuardar = UiDron.Btn(epa == null ? "Crear ficha" : "Guardar cambios", "primary", Ico.Check, clic: () => _ = GuardarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnGuardar, btnCancelar));
    }

    private async Task GuardarAsync()
    {
        if (guardando) return;
        MostrarError(null);

        var nombre = txtNombre.Text?.Trim() ?? string.Empty;
        var descripcion = txtDescripcion.Text?.Trim() ?? string.Empty;
        var sintomas = txtSintomas.Text?.Trim() ?? string.Empty;
        var manejo = txtManejo.Text?.Trim() ?? string.Empty;
        var notas = txtNotas.Text?.Trim() ?? string.Empty;
        var tipo = Valor(cmbTipo) as string ?? "ENFERMEDAD";
        var mesesProbables = Enumerable.Range(1, 12).Where(m => meses[m - 1].IsChecked == true).ToList();
        var temporadas = UiEpa.Lista(txtTemporadas.Text);
        var etiquetas = UiEpa.Lista(txtEtiquetas.Text);

        if (nombre.Length < 2) { MostrarError("El nombre debe tener al menos 2 caracteres."); return; }
        if (descripcion.Length == 0) { MostrarError("La descripción es obligatoria."); return; }
        if (sintomas.Length == 0) { MostrarError("Describe los síntomas."); return; }
        if (manejo.Length == 0) { MostrarError("Describe el manejo y control."); return; }

        var usuarioId = SesionActual.Usuario?.Id ?? 0;
        if (epa == null && usuarioId == 0) { MostrarError("No se pudo identificar al usuario de la sesión."); return; }

        guardando = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Guardando...");

        RespuestaApi<object> r;
        if (epa == null)
        {
            r = await WikiService.CrearEpaAsync(new
            {
                nombre,
                tipoEpa = tipo,
                descripcion,
                sintomas,
                manejoYControl = manejo,
                mesesProbables,
                temporadas,
                notasEstacionalidad = notas.Length == 0 ? null : notas,
                etiquetas,
                creadoPorUsuarioId = usuarioId,
            });
        }
        else
        {
            r = await WikiService.ActualizarEpaAsync(epa.Id, new
            {
                nombre,
                tipoEpa = tipo,
                descripcion,
                sintomas,
                manejoYControl = manejo,
                mesesProbables,
                temporadas,
                notasEstacionalidad = notas,
                etiquetas,
            });
        }

        guardando = false;
        btnGuardar.IsEnabled = true;
        TextoBoton(btnGuardar, epa == null ? "Crear ficha" : "Guardar cambios");

        if (r.Ok) Close(true);
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo guardar la ficha." : r.Mensaje);
    }
}
