using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Actividades;

public class AsignarAprendicesWindow : VentanaModal
{
    private readonly int actividadId;
    private readonly TextBox txtBuscar = Texto("Buscar aprendiz...");
    private readonly StackPanel lista = new() { Spacing = 4 };
    private readonly TextBlock lblSeleccion = UiDron.T("0 seleccionados", 12, UiDron.Muted);
    private readonly CalendarDatePicker dtLimite = Fecha();
    private readonly HashSet<int> elegidos = new();
    private readonly Button btnGuardar;
    private List<AprendizFicha> aprendices = new();
    private bool cargando = true;
    private bool guardando;

    public AsignarAprendicesWindow(int actividadId) : base("Asignar aprendices")
    {
        this.actividadId = actividadId;

        txtBuscar.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) PintarLista(); };

        Cuerpo.Children.Add(txtBuscar);
        Cuerpo.Children.Add(new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            Child = new ScrollViewer { MaxHeight = 280, Content = lista },
        });
        Cuerpo.Children.Add(lblSeleccion);
        Cuerpo.Children.Add(Campo("Fecha límite (opcional)", dtLimite));

        btnGuardar = UiDron.Btn("Asignar", "primary", Ico.Check, clic: () => _ = GuardarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnGuardar, btnCancelar));

        PintarLista();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var r = await ActividadesService.AprendicesAsync();
        cargando = false;
        if (!r.Ok) MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron cargar los aprendices." : r.Mensaje);
        aprendices = (r.Dato ?? new List<AprendizFicha>()).OrderBy(a => a.NombreCompleto, StringComparer.Create(new CultureInfo("es-CO"), true)).ToList();
        PintarLista();
    }

    private void PintarLista()
    {
        lista.Children.Clear();
        if (cargando)
        {
            lista.Children.Add(UiDron.T("Cargando aprendices...", 12, UiDron.Muted));
            return;
        }

        var q = Normalizar(txtBuscar.Text);
        var visibles = aprendices.Where(a => q.Length == 0 || Normalizar($"{a.NombreCompleto} {a.Identificacion} {a.IdFicha}").Contains(q)).ToList();
        if (visibles.Count == 0)
        {
            lista.Children.Add(UiDron.T("No hay aprendices para mostrar.", 12, UiDron.Muted));
            return;
        }

        foreach (var a in visibles)
        {
            var detalle = string.Join(" · ", new[] { a.IdFicha != null ? $"Ficha {a.IdFicha}" : null, a.Identificacion }.Where(x => !string.IsNullOrWhiteSpace(x)));
            var contenido = new StackPanel();
            contenido.Children.Add(UiDron.T(a.NombreCompleto, 14, UiDron.Texto, FontWeight.Medium, false));
            if (detalle.Length > 0) contenido.Children.Add(UiDron.T(detalle, 11, UiDron.Muted, envolver: false));

            var casilla = new CheckBox { Content = contenido, IsChecked = elegidos.Contains(a.Id) };
            var id = a.Id;
            casilla.IsCheckedChanged += (_, _) =>
            {
                if (casilla.IsChecked == true) elegidos.Add(id);
                else elegidos.Remove(id);
                lblSeleccion.Text = $"{elegidos.Count} seleccionado{(elegidos.Count != 1 ? "s" : string.Empty)}";
            };
            lista.Children.Add(casilla);
        }
    }

    private async Task GuardarAsync()
    {
        if (guardando) return;
        MostrarError(null);
        if (elegidos.Count == 0) { MostrarError("Elige al menos un aprendiz."); return; }

        guardando = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Asignando...");

        var limite = dtLimite.SelectedDate?.ToString("yyyy-MM-dd");
        var r = await ActividadesService.AsignarAsync(actividadId, elegidos.ToList(), limite);

        guardando = false;
        TextoBoton(btnGuardar, "Asignar");

        if (!r.Ok)
        {
            btnGuardar.IsEnabled = true;
            MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo asignar la actividad." : r.Mensaje);
            return;
        }

        var omitidas = r.Dato?.Omitidas ?? new List<OmisionAsignacion>();
        if (omitidas.Count == 0)
        {
            Close(true);
            return;
        }

        var nombres = aprendices.ToDictionary(a => a.Id, a => a.NombreCompleto);
        var detalle = string.Join(". ", omitidas.Select(o => $"{(nombres.TryGetValue(o.AprendizId, out var n) ? n : $"Aprendiz {o.AprendizId}")}: {o.Motivo}"));
        MostrarError($"Se asignaron {r.Dato?.Asignadas.Count ?? 0}. Omitidos: {detalle}");
        btnGuardar.IsEnabled = false;
    }

    private static string Normalizar(string? texto)
    {
        var d = (texto ?? string.Empty).Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        return new string(d.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }
}
