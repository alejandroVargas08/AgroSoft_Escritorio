using AgroSoft.Escritorio.Plataforma;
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
            var login = new LoginWindow();
            login.Opened += (_, _) => IconoMac.Aplicar("avares://AgroSoft.Escritorio/Assets/agrosoft-icono.png");
            escritorio.MainWindow = login;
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
