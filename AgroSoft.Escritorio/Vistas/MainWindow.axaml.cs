using AgroSoft.Escritorio.Api;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace AgroSoft.Escritorio.Vistas;

public partial class MainWindow : Window
{
    public MainWindow() : this(null)
    {
    }

    public MainWindow(Sesion? sesion)
    {
        InitializeComponent();
        LblUsuario.Text = sesion?.NombreCompleto ?? string.Empty;
        AbrirSeccion("Dashboard");
    }

    private void Menu_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string seccion }) AbrirSeccion(seccion);
    }

    private void AbrirSeccion(string seccion)
    {
        foreach (var hijo in PanelMenu.Children)
        {
            if (hijo is Button boton) boton.Classes.Set("activo", Equals(boton.Tag, seccion));
        }
        LblTitulo.Text = seccion;
        Contenido.Content = new TextBlock
        {
            Text = $"La sección {seccion} se construye en los siguientes pasos.",
            FontSize = 14,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    private void CerrarSesion_Click(object? sender, RoutedEventArgs e)
    {
        SesionActual.Cerrar();
        App.CambiarVentanaPrincipal(new LoginWindow());
        Close();
    }
}
