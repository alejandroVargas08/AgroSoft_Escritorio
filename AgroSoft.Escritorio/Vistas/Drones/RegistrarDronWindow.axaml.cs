using AgroSoft.Escritorio.Api;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AgroSoft.Escritorio.Vistas.Drones;

public partial class RegistrarDronWindow : Window
{
    private string tipoCamara = "RGB";

    public RegistrarDronWindow()
    {
        InitializeComponent();
        Opened += (_, _) => TxtNombre.Focus();
    }

    private void Camara_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tipo }) return;
        tipoCamara = tipo;
        BtnRgb.Classes.Set("seleccionada", tipo == "RGB");
        BtnMulti.Classes.Set("seleccionada", tipo == "MULTIESPECTRAL");
    }

    private async void Guardar_Click(object? sender, RoutedEventArgs e)
    {
        var nombre = TxtNombre.Text?.Trim() ?? string.Empty;
        var modelo = TxtModelo.Text?.Trim() ?? string.Empty;
        var serie = TxtSerie.Text?.Trim();
        if (nombre.Length < 2 || modelo.Length < 2)
        {
            MostrarError("Escribe el nombre y el modelo del dron.");
            return;
        }

        BtnGuardar.IsEnabled = false;
        BtnGuardar.Content = "Registrando...";
        PanelError.IsVisible = false;

        var r = await DronesService.CrearDronAsync(nombre, modelo, string.IsNullOrEmpty(serie) ? null : serie, tipoCamara, SwRtk.IsChecked == true);

        BtnGuardar.IsEnabled = true;
        BtnGuardar.Content = "Registrar dron";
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
