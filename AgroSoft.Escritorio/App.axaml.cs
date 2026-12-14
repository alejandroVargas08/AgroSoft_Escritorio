using System;
using AgroSoft.Escritorio.Plataforma;
using AgroSoft.Escritorio.Vistas.Login;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace AgroSoft.Escritorio;

public partial class App : Application
{
    public static string Recurso(string ruta) => $"avares://{typeof(App).Assembly.GetName().Name}/{ruta.TrimStart('/')}";

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // Carga el historial de lecturas y borra los registros de más de 90 días (en segundo plano).
        _ = System.Threading.Tasks.Task.Run(Mqtt.HistorialLecturas.Inicializar);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime escritorio)
        {
            escritorio.ShutdownMode = ShutdownMode.OnLastWindowClose;
            Tema.Cargar(); // modo claro o nocturno guardado
            IconoMac.Aplicar(Recurso("Assets/agrosoft-icono.png"));
            var login = new LoginWindow();
            login.Opened += (_, _) => IconoMac.Aplicar(Recurso("Assets/agrosoft-icono.png"));
            escritorio.MainWindow = login;
        }

        base.OnFrameworkInitializationCompleted();
    }

    public static void CambiarVentanaPrincipal(Window nueva)
    {
        if (Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime escritorio)
        {
            if (escritorio.MainWindow is { } anterior && anterior != nueva) CopiarTamano(anterior, nueva);
            escritorio.MainWindow = nueva;
        }
        nueva.Show();
    }

    private static void CopiarTamano(Window anterior, Window nueva)
    {
        if (anterior.WindowState == WindowState.FullScreen)
        {
            nueva.WindowState = WindowState.FullScreen;
            return;
        }

        if (anterior.WindowState == WindowState.Maximized && !OperatingSystem.IsMacOS())
        {
            nueva.WindowState = WindowState.Maximized;
            return;
        }

        var ancho = anterior.Bounds.Width;
        var alto = anterior.Bounds.Height;
        if (ancho < 1 || alto < 1) return;

        nueva.WindowStartupLocation = WindowStartupLocation.Manual;
        nueva.WindowState = WindowState.Normal;
        nueva.Width = Math.Max(ancho, nueva.MinWidth);
        nueva.Height = Math.Max(alto, nueva.MinHeight);
        nueva.Position = anterior.Position;
    }
}
