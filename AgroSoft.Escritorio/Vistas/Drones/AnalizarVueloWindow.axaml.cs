using System.Globalization;
using AgroSoft.Escritorio.Api;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Lucide.Avalonia;
using AgroSoft.Escritorio.Vistas.Comun;

namespace AgroSoft.Escritorio.Vistas.Drones;

public partial class AnalizarVueloWindow : Window
{
    private readonly int vueloId;

    public AnalizarVueloWindow() : this(0, 0)
    {
    }

    public AnalizarVueloWindow(int vueloId, int capturas)
    {
        InitializeComponent();
        ModalSuperpuesto.Preparar(this);
        this.vueloId = vueloId;
        LblCapturas.Text = capturas == 1 ? "Se analizará 1 captura." : $"Se analizarán {capturas} capturas.";
    }

    private void Ia_Changed(object? sender, RoutedEventArgs e) => PanelContexto.IsVisible = SwIa.IsChecked == true;

    private void Avanzada_Click(object? sender, RoutedEventArgs e)
    {
        PanelAvanzada.IsVisible = !PanelAvanzada.IsVisible;
        IcoAvanzada.Kind = PanelAvanzada.IsVisible ? LucideIconKind.ChevronDown : LucideIconKind.ChevronRight;
    }

    private void Restaurar_Click(object? sender, RoutedEventArgs e)
    {
        TxtSinVegetacion.Text = "0.2";
        TxtEstres.Text = "0.4";
        TxtSaludable.Text = "0.6";
        TxtCritico.Text = "30";
    }

    private static bool Numero(TextBox caja, out double valor) =>
        double.TryParse((caja.Text ?? string.Empty).Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out valor);

    private async void Iniciar_Click(object? sender, RoutedEventArgs e)
    {
        if (!Numero(TxtSinVegetacion, out var sinVegetacion) || !Numero(TxtEstres, out var estres)
            || !Numero(TxtSaludable, out var saludable) || !Numero(TxtCritico, out var critico))
        {
            MostrarError("Revisa la configuración avanzada: todos los valores deben ser números.");
            return;
        }
        if (!(sinVegetacion < estres && estres < saludable))
        {
            MostrarError("Los umbrales deben ir de menor a mayor: sin vegetación < estrés < saludable.");
            return;
        }
        if (critico is < 1 or > 100)
        {
            MostrarError("El % crítico debe estar entre 1 y 100.");
            return;
        }

        var usarIa = SwIa.IsChecked == true;
        var contexto = TxtContexto.Text?.Trim();
        BtnIniciar.IsEnabled = false;
        BtnIniciar.Content = "Iniciando...";
        PanelError.IsVisible = false;

        var r = await AnalisisService.SolicitarAsync(vueloId, usarIa, usarIa && !string.IsNullOrEmpty(contexto) ? contexto : null,
            sinVegetacion, estres, saludable, critico);

        BtnIniciar.IsEnabled = true;
        BtnIniciar.Content = "Iniciar análisis";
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
