using System;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Comun;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Login;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace AgroSoft.Escritorio.Vistas.Principal;

public partial class MainWindow : Window
{
    private readonly Sesion? sesion;

    public MainWindow() : this(null)
    {
    }

    public MainWindow(Sesion? sesion)
    {
        InitializeComponent();
        this.sesion = sesion;

        var nombre = sesion?.NombreCompleto ?? string.Empty;
        LblNombre.Text = nombre;
        LblRol.Text = sesion?.EsAdministrador == true ? "Administrador" : "Usuario";
        LblInicial.Text = nombre.Length > 0 ? nombre[..1].ToUpperInvariant() : "U";

        try
        {
            ImgLogo.Source = new Bitmap(AssetLoader.Open(new Uri("avares://AgroSoft.Escritorio/Assets/logo-agrosoft.png")));
        }
        catch (Exception)
        {
        }

        Abrir("inicio");
    }

    private void Menu_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string seccion }) Abrir(seccion);
    }

    private void Inferior_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string seccion }) Abrir(seccion);
    }

    private void Abrir(string seccion)
    {
        foreach (var hijo in PanelMenu.Children)
        {
            if (hijo is Button boton) boton.Classes.Set("activo", Equals(boton.Tag, seccion));
        }
        Contenido.Content = CrearVista(seccion);
    }

    private void MostrarVista(Control vista) => Contenido.Content = vista;

    private Control CrearVista(string seccion) => seccion switch
    {
        "conexiones" => new EnConstruccionView("Conexiones", "Estaciones IoT y sensores conectados por MQTT."),
        "drones" => new DronesView(MostrarVista),
        "agrobot" => new EnConstruccionView("Consultas / AgroBot", "Asistente agrícola con IA: preguntas y análisis de fotos."),
        "notificaciones" => new EnConstruccionView("Notificaciones", "Alertas de sensores, vuelos y novedades."),
        "perfil" => new EnConstruccionView("Perfil", sesion?.Correo ?? string.Empty),
        "configuracion" => new EnConstruccionView("Configuración", "Preferencias de la aplicación de escritorio."),
        _ => new EnConstruccionView($"Hola, {sesion?.Nombre ?? "bienvenido"}", "Resumen de tu finca: sensores, vuelos y alertas."),
    };

    private void PedirCierre_Click(object? sender, RoutedEventArgs e) => ModalCierre.IsVisible = true;

    private void CancelarCierre_Click(object? sender, RoutedEventArgs e) => ModalCierre.IsVisible = false;

    private void CerrarSesion_Click(object? sender, RoutedEventArgs e)
    {
        SesionActual.Cerrar();
        App.CambiarVentanaPrincipal(new LoginWindow());
        Close();
    }
}