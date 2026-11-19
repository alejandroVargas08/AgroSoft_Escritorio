using AgroSoft.Escritorio.Vistas.Login;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace AgroSoft.Escritorio;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime escritorio)
        {
            escritorio.ShutdownMode = ShutdownMode.OnLastWindowClose;
            escritorio.MainWindow = new LoginWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }

    public static void CambiarVentanaPrincipal(Window nueva)
    {
        if (Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime escritorio)
        {
            escritorio.MainWindow = nueva;
        }
        nueva.Show();
    }
}
