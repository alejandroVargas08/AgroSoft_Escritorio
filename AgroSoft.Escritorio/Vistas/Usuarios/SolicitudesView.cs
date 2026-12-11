using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Inicio;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Usuarios;

public class SolicitudesView : UserControl
{
    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel lista = new();

    private List<UsuarioAdmin> solicitudes = new();
    private List<FichaFormacion> programas = new();

    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public SolicitudesView()
    {
        Content = raiz;
        DetachedFromVisualTree += (_, _) => visible = false;
        Pintar();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var tSolicitudes = UsuariosAdminService.SolicitudesAsync();
        var tProgramas = UsuariosAdminService.ProgramasAsync();

        var rSolicitudes = await tSolicitudes;
        var rProgramas = await tProgramas;

        solicitudes = rSolicitudes.Dato ?? new List<UsuarioAdmin>();
        programas = rProgramas.Ok ? rProgramas.Dato ?? new List<FichaFormacion>() : new List<FichaFormacion>();

        error = rSolicitudes.Ok ? null : string.IsNullOrWhiteSpace(rSolicitudes.Mensaje) ? "No se pudieron cargar las solicitudes." : rSolicitudes.Mensaje;
        cargando = false;
        if (!visible) return;
        Pintar();
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private async Task AbrirAsync(UsuarioAdmin usuario)
    {
        if (Ventana() is not Window ventana) return;
        await new SolicitudResolverWindow(usuario, programas).ShowDialog(ventana);
        await CargarAsync();
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        var cabecera = UiDron.Cabecera("Solicitudes de acceso", "Instructores y administradores pendientes de aprobación", null, Array.Empty<Control>());
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        var instructores = solicitudes.Count(s => s.Solicitud?.RolSolicitado == "Instructor");
        var administradores = solicitudes.Count(s => s.Solicitud?.RolSolicitado == "Administrador");
        var resumen = UiDron.Rejilla(3, 12, new Control[]
        {
            UiDron.StatCard(Ico.Alerta, "Pendientes", UiDron.T(solicitudes.Count.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, solicitudes.Count > 0 ? "red" : "emerald"),
            UiDron.StatCard(Ico.Info, "Instructores", UiDron.T(instructores.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "blue"),
            UiDron.StatCard(Ico.Info, "Administradores", UiDron.T(administradores.ToString(), 20, UiDron.Texto, FontWeight.Bold)),
        });
        resumen.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(resumen);

        if (error != null)
        {
            var t = UiDron.T(error, 14, "#DC2626");
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }
        if (cargando)
        {
            var t = UiDron.T("Cargando solicitudes...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        raiz.Children.Add(lista);
        PintarLista();
    }

    private void PintarLista()
    {
        lista.Children.Clear();

        if (!cargando && solicitudes.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio(Ico.CheckCirculo, "Sin solicitudes pendientes", "Cuando alguien pida acceso como instructor o administrador, aparecerá aquí."));
            return;
        }

        lista.Children.Add(UiDron.Rejilla(2, 12, solicitudes.Select(Tarjeta)));
    }

    private Control Tarjeta(UsuarioAdmin usuario)
    {
        var solicitud = usuario.Solicitud;

        var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
        var nombre = new StackPanel();
        nombre.Children.Add(UiDron.T(usuario.NombreCompleto, 15, UiDron.Texto, FontWeight.SemiBold));
        var correo = UiDron.T(usuario.Correo, 12, UiDron.Muted);
        correo.MaxLines = 1;
        correo.TextTrimming = TextTrimming.CharacterEllipsis;
        nombre.Children.Add(correo);
        arriba.Children.Add(nombre);
        var rol = UiUsuario.Rol(solicitud?.RolSolicitado ?? "Instructor");
        rol.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top;
        Grid.SetColumn(rol, 1);
        arriba.Children.Add(rol);

        var panel = new StackPanel();
        panel.Children.Add(arriba);

        if (!string.IsNullOrWhiteSpace(solicitud?.Cargo))
        {
            var cargo = UiDron.T($"Cargo: {solicitud!.Cargo}", 12, UiDron.Primario, FontWeight.Medium);
            cargo.Margin = new Thickness(0, 0, 0, 4);
            panel.Children.Add(cargo);
        }

        if (!string.IsNullOrWhiteSpace(solicitud?.Motivo))
        {
            var motivo = UiDron.T(solicitud!.Motivo, 12, UiDron.Muted);
            motivo.MaxLines = 2;
            motivo.TextTrimming = TextTrimming.CharacterEllipsis;
            motivo.Margin = new Thickness(0, 0, 0, 8);
            panel.Children.Add(motivo);
        }

        var fichas = solicitud?.FichasACargo.Count ?? 0;
        var pie = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        pie.Children.Add(UiDron.IconoTexto(Ico.Calendario, UiInicio.HaceCuanto(solicitud?.SolicitadoEn ?? usuario.CreadoEn ?? string.Empty), UiDron.Muted, 12));
        var detalle = UiDron.T(fichas > 0 ? $"{fichas} ficha{(fichas != 1 ? "s" : string.Empty)} pedida{(fichas != 1 ? "s" : string.Empty)}" : "Sin fichas pedidas", 12, UiDron.Muted);
        Grid.SetColumn(detalle, 1);
        pie.Children.Add(detalle);
        panel.Children.Add(new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 8, 0, 0),
            Child = pie,
        });

        var tarjeta = new Border
        {
            Background = UiDron.C("#FFFFFF"),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16),
            Child = panel,
        };
        tarjeta.PointerEntered += (_, _) => tarjeta.BoxShadow = BoxShadows.Parse("0 4 6 -1 #1A000000");
        tarjeta.PointerExited += (_, _) => tarjeta.BoxShadow = default;
        return UiCultivo.Clic(tarjeta, () => _ = AbrirAsync(usuario));
    }
}
