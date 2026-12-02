using Avalonia.Controls;
using Avalonia.Interactivity;
using AgroSoft.Escritorio.Vistas.Comun;

namespace AgroSoft.Escritorio.Vistas.Login;

public partial class CodigoDosPasosWindow : Window
{
    public CodigoDosPasosWindow() : this(string.Empty)
    {
    }

    public CodigoDosPasosWindow(string mensaje)
    {
        InitializeComponent();
        ModalSuperpuesto.Preparar(this);
        LblMensaje.Text = mensaje;
        Opened += (_, _) => TxtCodigo.Focus();
    }

    private void Verificar_Click(object? sender, RoutedEventArgs e)
    {
        var codigo = TxtCodigo.Text?.Trim();
        if (string.IsNullOrEmpty(codigo))
        {
            TxtCodigo.Focus();
            return;
        }
        Close(codigo);
    }

    private void Cancelar_Click(object? sender, RoutedEventArgs e) => Close(null);
}
