using AgroSoft.Escritorio.Api;
using Avalonia.Controls;
using Avalonia.Interactivity;
using AgroSoft.Escritorio.Vistas.Comun;

namespace AgroSoft.Escritorio.Vistas.Drones;

public partial class RegistrarDronWindow : Window
{
    private readonly Dron? editando;
    private string tipoCamara = "MULTIESPECTRAL";

    public RegistrarDronWindow() : this(null)
    {
    }

    public RegistrarDronWindow(Dron? dron)
    {
        InitializeComponent();
        ModalSuperpuesto.Preparar(this);
        editando = dron;
        if (dron != null)
        {
            Title = "Editar dron";
            LblTitulo.Text = "Editar dron";
            BtnGuardar.Content = "Guardar cambios";
            TxtNombre.Text = dron.Nombre;
            TxtModelo.Text = dron.Modelo;
            TxtSerie.Text = dron.NumeroSerie ?? string.Empty;
            ChkRtk.IsChecked = dron.TieneRtk;
            MarcarCamara(dron.TipoCamara);
        }
        Opened += (_, _) => TxtNombre.Focus();
    }

    private void Camara_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tipo }) MarcarCamara(tipo);
    }

    private void MarcarCamara(string tipo)
    {
        tipoCamara = tipo;
        BtnRgb.Classes.Set("seleccionada", tipo == "RGB");
        BtnMulti.Classes.Set("seleccionada", tipo == "MULTIESPECTRAL");
    }

    private async void Guardar_Click(object? sender, RoutedEventArgs e)
    {
        var nombre = TxtNombre.Text?.Trim() ?? string.Empty;
        var modelo = TxtModelo.Text?.Trim() ?? string.Empty;
        var serie = TxtSerie.Text?.Trim();
        if (nombre.Length < 3)
        {
            MostrarError("El nombre debe tener al menos 3 caracteres");
            return;
        }
        if (modelo.Length == 0)
        {
            MostrarError("Escribe el modelo del dron");
            return;
        }

        var textoBoton = editando == null ? "Registrar dron" : "Guardar cambios";
        BtnGuardar.IsEnabled = false;
        BtnGuardar.Content = "Guardando...";
        PanelError.IsVisible = false;

        var serieFinal = string.IsNullOrEmpty(serie) ? null : serie;
        var r = editando == null
            ? await DronesService.CrearDronAsync(nombre, modelo, serieFinal, tipoCamara, ChkRtk.IsChecked == true)
            : await DronesService.ActualizarDronAsync(editando.Id, nombre, modelo, serieFinal, tipoCamara, ChkRtk.IsChecked == true);

        BtnGuardar.IsEnabled = true;
        BtnGuardar.Content = textoBoton;
        if (r.Ok)
        {
            Close(r.Dato ?? editando ?? new Dron());
            return;
        }
        MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo guardar el dron" : r.Mensaje);
    }

    private void Cancelar_Click(object? sender, RoutedEventArgs e) => Close(null);

    private void MostrarError(string mensaje)
    {
        LblError.Text = mensaje;
        PanelError.IsVisible = true;
    }
}
