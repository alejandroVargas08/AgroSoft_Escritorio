using System;
using System.Collections.Generic;
using System.Linq;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.AgroBot;
using AgroSoft.Escritorio.Vistas.Comun;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Inicio;
using AgroSoft.Escritorio.Vistas.Login;
using AgroSoft.Escritorio.Vistas.Perfil;
using AgroSoft.Escritorio.Vistas.Tareas;
using AgroSoft.Escritorio.Vistas.Territorio;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Lucide.Avalonia;
using Path = Avalonia.Controls.Shapes.Path;
using AgroSoft.Escritorio.Vistas.Inventario;
using AgroSoft.Escritorio.Vistas.Conexiones;
using AgroSoft.Escritorio.Vistas.Notificaciones;
using AgroSoft.Escritorio.Vistas.Actividades;
using AgroSoft.Escritorio.Vistas.Incidencias;
using AgroSoft.Escritorio.Vistas.Tratamientos;
using AgroSoft.Escritorio.Vistas.Reportes;
using AgroSoft.Escritorio.Vistas.Novedades;
using AgroSoft.Escritorio.Vistas.Fichas;
using AgroSoft.Escritorio.Vistas.Usuarios;
using AgroSoft.Escritorio.Vistas.Roles;
using AgroSoft.Escritorio.Vistas.Programas;
using AgroSoft.Escritorio.Vistas.Unidades;
using AgroSoft.Escritorio.Vistas.ConfigSistema;
using AgroSoft.Escritorio.Vistas.Wiki;
using AgroSoft.Escritorio.Vistas.Configuracion;

namespace AgroSoft.Escritorio.Vistas.Principal;

public partial class MainWindow : Window
{
    private readonly Sesion? sesion;
    private readonly IReadOnlyList<OpcionMenu> opciones;
    private readonly ChatBotFlotante flotante = new();
    private VigilanteAnomalias? vigilante;

    public MainWindow() : this(null)
    {
    }

    public MainWindow(Sesion? sesion)
    {
        InitializeComponent();
        this.sesion = sesion;

        var rol = sesion?.Rol ?? RolUsuario.Usuario;
        opciones = MenuPorRol.Para(rol);

        var nombre = sesion?.NombreCompleto ?? string.Empty;
        LblNombre.Text = nombre;
        LblRol.Text = MenuPorRol.Etiqueta(rol);
        LblInicial.Text = nombre.Length > 0 ? nombre[..1].ToUpperInvariant() : "U";
        BtnNovedad.IsVisible = rol == RolUsuario.Aprendiz;

        try
        {
            ImgLogo.Source = new Bitmap(AssetLoader.Open(new Uri(App.Recurso("Assets/logo-agrosoft.png"))));
        }
        catch (Exception)
        {
        }

        foreach (var opcion in opciones) PanelMenu.Children.Add(CrearBoton(opcion));

        if (Content is Grid raiz) raiz.Children.Insert(1, flotante);

        Abrir(opciones[0].Clave);

        // RF30: avisos emergentes de anomalías nuevas para quien ve el menú Anomalías
        if (opciones.Any(o => o.Clave == "anomalias"))
        {
            var v = new VigilanteAnomalias(this, () => Abrir("anomalias"));
            vigilante = v;
            Opened += (_, _) => v.Iniciar();
            Closed += (_, _) => v.Detener();
        }

        AvisosEnVivo.Cambio += ActualizarInsignia;
        AvisosEnVivo.Nuevas += MostrarAvisos;
        Closed += (_, _) =>
        {
            AvisosEnVivo.Cambio -= ActualizarInsignia;
            AvisosEnVivo.Nuevas -= MostrarAvisos;
            AvisosEnVivo.Detener();
        };
        AvisosEnVivo.Iniciar();
    }

    private void ActualizarInsignia()
    {
        var total = AvisosEnVivo.NoLeidas;
        InsigniaAvisos.IsVisible = total > 0;
        LblAvisos.Text = total > 9 ? "9+" : total.ToString();
    }

    private string Destino(Notificacion n)
    {
        var rol = sesion?.Rol ?? RolUsuario.Usuario;
        var destino = n.Tipo switch
        {
            "tarea" => rol == RolUsuario.Aprendiz ? "mis-tareas" : "por-revisar",
            "novedad" => rol == RolUsuario.Aprendiz ? "mis-novedades" : "novedades",
            "insumo_bajo" or "herramienta_danada" => "inventario",
            "solicitud" => "solicitudes",
            _ => "notificaciones",
        };
        return opciones.Any(o => o.Clave == destino) ? destino : "notificaciones";
    }

    private static string IconoDe(string tipo) => tipo switch
    {
        "tarea" => "ClipboardCheck",
        "novedad" => "CircleExclamationPoint",
        "insumo_bajo" or "herramienta_danada" => "Package",
        "sensor" or "alerta" => "Radio",
        "solicitud" => "UserPlus",
        _ => "Bell",
    };

    private void MostrarAvisos(List<Notificacion> nuevas)
    {
        foreach (var n in nuevas.Take(3)) MostrarAviso(n);
    }

    private void MostrarAviso(Notificacion n)
    {
        var icono = new Border
        {
            Width = 36,
            Height = 36,
            CornerRadius = new Avalonia.CornerRadius(18),
            Background = UiDron.C("#EBF3ED"),
            VerticalAlignment = VerticalAlignment.Top,
            Child = UiDron.I(IconoDe(n.Tipo), UiDron.Primario, 18),
        };
        var titulo = UiDron.T(n.Titulo, 14, UiDron.Texto, FontWeight.SemiBold);
        var mensaje = UiDron.T(n.Mensaje, 13, UiDron.Muted);
        mensaje.MaxLines = 2;
        mensaje.TextTrimming = TextTrimming.CharacterEllipsis;
        var textos = new StackPanel { Spacing = 2, Margin = new Avalonia.Thickness(12, 0, 8, 0) };
        textos.Children.Add(titulo);
        textos.Children.Add(mensaje);

        Border? tarjeta = null;
        var cerrar = UiDron.Btn(string.Empty, "ghost", Ico.X, true, () => QuitarAviso(tarjeta));
        cerrar.Padding = new Avalonia.Thickness(4);
        cerrar.VerticalAlignment = VerticalAlignment.Top;

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        grid.Children.Add(icono);
        Grid.SetColumn(textos, 1);
        grid.Children.Add(textos);
        Grid.SetColumn(cerrar, 2);
        grid.Children.Add(cerrar);

        tarjeta = new Border
        {
            Background = Brushes.White,
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Avalonia.Thickness(1),
            CornerRadius = new Avalonia.CornerRadius(12),
            Padding = new Avalonia.Thickness(12),
            BoxShadow = BoxShadows.Parse("0 10 25 -5 #33000000"),
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
            Child = grid,
        };
        var destino = Destino(n);
        tarjeta.PointerReleased += async (_, e) =>
        {
            if (e.InitialPressMouseButton != Avalonia.Input.MouseButton.Left) return;
            QuitarAviso(tarjeta);
            Abrir(destino);
            await NotificacionesService.MarcarLeidaAsync(n.Id);
            await AvisosEnVivo.RefrescarAsync();
        };

        PilaAvisos.Children.Insert(0, tarjeta);
        while (PilaAvisos.Children.Count > 3) PilaAvisos.Children.RemoveAt(PilaAvisos.Children.Count - 1);

        var reloj = new Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(7) };
        reloj.Tick += (_, _) =>
        {
            reloj.Stop();
            QuitarAviso(tarjeta);
        };
        reloj.Start();
    }

    private void QuitarAviso(Border? tarjeta)
    {
        if (tarjeta != null) PilaAvisos.Children.Remove(tarjeta);
    }

    private Button CrearBoton(OpcionMenu opcion)
    {
        var contenido = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        contenido.Children.Add(new LucideIcon { Kind = UiDron.Kind(opcion.Icono), Size = 18, StrokeWidth = 2, VerticalAlignment = VerticalAlignment.Center });
        contenido.Children.Add(new TextBlock { Text = opcion.Titulo, VerticalAlignment = VerticalAlignment.Center });

        var boton = new Button { Tag = opcion.Clave, Content = contenido };
        boton.Classes.Add("nav");
        boton.Click += Menu_Click;
        return boton;
    }

    private void Menu_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string seccion }) Abrir(seccion);
    }

    private void Inferior_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string seccion }) Abrir(seccion);
    }

    private void ReportarNovedad_Click(object? sender, RoutedEventArgs e) => Abrir("mis-novedades");

    private void Abrir(string seccion)
    {
        foreach (var hijo in PanelMenu.Children)
        {
            if (hijo is Button boton) boton.Classes.Set("activo", Equals(boton.Tag, seccion));
        }
        flotante.Ocultar(false);
        Contenido.Content = CrearVista(seccion);
    }

    private void MostrarVista(Control vista) => Contenido.Content = vista;

    private Control CrearVista(string seccion)
    {
        switch (seccion)
        {
            case "config-sistema":
                return new ConfigSistemaView();
            case "wiki-epa":
                return new WikiEpaView(Abrir);
            case "unidades":
                return new UnidadesView();
            case "roles":
                return new RolesPermisosView();
            case "programas":
                return new ProgramasView();
            case "solicitudes":
                return new SolicitudesView();
            case "usuarios":
                return new UsuariosView();
            case "mis-fichas":
                return new FichasView();
            case "mis-novedades":
                return new MisNovedadesView();
            case "novedades":
                return new NovedadesView();
            case "reportes":
                return new ReportesView();
            case "tratamientos":
                return new TratamientosView();
            case "drones":
                return new DronesView(MostrarVista);
            case "lotes":
                return new LotesView(MostrarVista);
            case "agrobot":
                return new AgroBotView(enChat => flotante.Ocultar(enChat));
            case "cultivos":
                return new CultivosView();
            case "conexiones":
                return new ConexionesView();
            case "anomalias":
                return new AnomaliasView();
            case "mis-tareas":
                return new MisTareasView();
            case "inventario":
                return new InventarioView();
            case "por-revisar":
                return new PorRevisarView();
            case "perfil":
                return new PerfilView(sesion);
            case "actividades":
                return new ActividadesView();
            case "incidencias":
                return new IncidenciasView();
            case "notificaciones":
                return new NotificacionesView();
            case "configuracion":
                return new ConfiguracionView(() => ModalCierre.IsVisible = true);
            case "inicio":
                return (sesion?.Rol ?? RolUsuario.Usuario) switch
                {
                    RolUsuario.Administrador => new InicioAdminView(Abrir),
                    RolUsuario.Instructor => new InicioInstructorView(Abrir),
                    _ => new InicioAprendizView(Abrir),
                };
        }

        var opcion = opciones.FirstOrDefault(o => o.Clave == seccion) ?? opciones[0];
        return new EnConstruccionView(opcion.Titulo, opcion.Descripcion);
    }

    private void PedirCierre_Click(object? sender, RoutedEventArgs e) => ModalCierre.IsVisible = true;

    private void CancelarCierre_Click(object? sender, RoutedEventArgs e) => ModalCierre.IsVisible = false;

    private void CerrarSesion_Click(object? sender, RoutedEventArgs e)
    {
        SesionActual.Cerrar();
        App.CambiarVentanaPrincipal(new LoginWindow());
        Close();
    }
}
