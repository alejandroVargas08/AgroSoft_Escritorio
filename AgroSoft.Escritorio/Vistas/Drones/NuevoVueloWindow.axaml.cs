using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AgroSoft.Escritorio.Api;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AgroSoft.Escritorio.Vistas.Drones;

public partial class NuevoVueloWindow : Window
{
    public NuevoVueloWindow() : this(new List<Dron>(), null)
    {
    }

    public NuevoVueloWindow(List<Dron> drones, int? dronId)
    {
        InitializeComponent();
        DtFecha.SelectedDate = DateTime.Today;

        CmbDron.Items.Add(new ComboBoxItem { Content = "Seleccionar dron...", Tag = null });
        foreach (var d in drones) CmbDron.Items.Add(new ComboBoxItem { Content = d.Nombre, Tag = d.Id });
        CmbDron.SelectedItem = CmbDron.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (i.Tag as int?) == (dronId ?? (drones.Count == 1 ? (int?)drones[0].Id : null)))
                               ?? CmbDron.Items[0];

        Opened += async (_, _) =>
        {
            CmbLote.Items.Add(new ComboBoxItem { Content = "Cargando lotes...", Tag = null });
            CmbLote.SelectedIndex = 0;
            var lotes = await DronesService.ListarLotesAsync();
            CmbLote.Items.Clear();
            CmbLote.Items.Add(new ComboBoxItem { Content = "Seleccionar lote...", Tag = null });
            foreach (var l in lotes.Dato ?? new List<LoteSimple>()) CmbLote.Items.Add(new ComboBoxItem { Content = l.Nombre, Tag = l.Id });
            CmbLote.SelectedIndex = 0;
            if (!lotes.Ok) MostrarError($"No se pudieron cargar los lotes. {lotes.Mensaje}");
            TxtNombre.Focus();
        };
    }

    private static int? Id(ComboBox combo) => (combo.SelectedItem as ComboBoxItem)?.Tag as int?;

    private async void Lote_Changed(object? sender, SelectionChangedEventArgs e)
    {
        var loteId = Id(CmbLote);
        PanelDetalleLote.IsVisible = loteId != null;
        CmbSublote.Items.Clear();
        CmbCultivo.Items.Clear();
        if (loteId is not int id) return;

        CmbSublote.Items.Add(new ComboBoxItem { Content = "Cargando...", Tag = null });
        CmbCultivo.Items.Add(new ComboBoxItem { Content = "Cargando...", Tag = null });
        CmbSublote.SelectedIndex = 0;
        CmbCultivo.SelectedIndex = 0;

        var sublotes = await DronesService.ListarSublotesAsync(id);
        var cultivos = await DronesService.ListarCultivosAsync(id);
        if (Id(CmbLote) != id) return;

        CmbSublote.Items.Clear();
        CmbSublote.Items.Add(new ComboBoxItem { Content = "Todo el lote", Tag = null });
        foreach (var s in sublotes.Dato ?? new List<LoteSimple>()) CmbSublote.Items.Add(new ComboBoxItem { Content = s.Nombre, Tag = s.Id });
        CmbSublote.SelectedIndex = 0;

        CmbCultivo.Items.Clear();
        CmbCultivo.Items.Add(new ComboBoxItem { Content = "Sin cultivo", Tag = null });
        foreach (var c in cultivos.Dato ?? new List<CultivoSimple>()) CmbCultivo.Items.Add(new ComboBoxItem { Content = c.NombreCultivo, Tag = c.Id });
        CmbCultivo.SelectedIndex = 0;
    }

    private async void Guardar_Click(object? sender, RoutedEventArgs e)
    {
        var dronId = Id(CmbDron);
        var loteId = Id(CmbLote);
        var nombre = TxtNombre.Text?.Trim() ?? string.Empty;
        var alturaTexto = TxtAltura.Text?.Trim().Replace(',', '.') ?? string.Empty;
        double? altura = null;

        if (dronId is not int dron) { MostrarError("Selecciona el dron que hizo el vuelo."); return; }
        if (nombre.Length < 3) { MostrarError("El nombre del vuelo debe tener mínimo 3 caracteres."); return; }
        if (DtFecha.SelectedDate is not DateTime fecha) { MostrarError("Selecciona la fecha del vuelo."); return; }
        if (alturaTexto.Length > 0)
        {
            if (!double.TryParse(alturaTexto, NumberStyles.Float, CultureInfo.InvariantCulture, out var a) || a <= 0)
            {
                MostrarError("La altura debe ser un número mayor que 0.");
                return;
            }
            altura = a;
        }
        if (loteId is not int lote) { MostrarError("Selecciona el lote que se sobrevoló."); return; }

        var observaciones = TxtObservaciones.Text?.Trim();
        BtnGuardar.IsEnabled = false;
        BtnGuardar.Content = "Registrando...";
        PanelError.IsVisible = false;

        var r = await DronesService.CrearVueloAsync(dron, nombre, fecha.ToString("yyyy-MM-dd"), altura, lote,
            Id(CmbSublote), Id(CmbCultivo), string.IsNullOrEmpty(observaciones) ? null : observaciones);

        BtnGuardar.IsEnabled = true;
        BtnGuardar.Content = "Registrar vuelo";
        if (r.Ok && r.Dato != null)
        {
            Close(r.Dato);
            return;
        }
        MostrarError(r.Mensaje);
    }

    private void MostrarError(string mensaje)
    {
        LblError.Text = mensaje;
        PanelError.IsVisible = true;
    }
}
