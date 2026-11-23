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

public class SolicitudResolverWindow : VentanaModal
{
    private readonly UsuarioAdmin usuario;
    private readonly string rolSolicitado;
    private readonly List<CheckBox> fichas = new();
    private readonly TextBox txtMotivo = Texto("Motivo del rechazo (obligatorio al rechazar)...", multilinea: true);
    private bool trabajando;

    public SolicitudResolverWindow(UsuarioAdmin usuario, List<FichaFormacion> programas) : base("Solicitud de acceso")
    {
        this.usuario = usuario;
        Width = 600;

        var solicitud = usuario.Solicitud;
        rolSolicitado = solicitud?.RolSolicitado ?? "Instructor";

        string Texto(string? valor) => string.IsNullOrWhiteSpace(valor) ? "—" : valor;

        Cuerpo.Children.Add(UiDron.Fila(8, UiUsuario.Rol(rolSolicitado), UiUsuario.Estado(usuario.Estado)));

        Cuerpo.Children.Add(UiDron.T(usuario.NombreCompleto, 18, UiDron.Texto, FontWeight.Bold));

        Cuerpo.Children.Add(UiDron.Rejilla(2, 8, new Control[]
        {
            UiDron.Dato("Correo", Texto(usuario.Correo)),
            UiDron.Dato("Identificación", Texto(usuario.Identificacion)),
            UiDron.Dato("Teléfono", Texto(usuario.Telefono)),
            UiDron.Dato("Cargo", Texto(solicitud?.Cargo)),
            UiDron.Dato("Solicitada", UiInicio.HaceCuanto(solicitud?.SolicitadoEn ?? usuario.CreadoEn ?? string.Empty)),
            UiDron.Dato("Rol solicitado", rolSolicitado),
        }));

        if (!string.IsNullOrWhiteSpace(solicitud?.Motivo))
        {
            Cuerpo.Children.Add(UiDron.T("Motivo de la solicitud", 14, UiDron.Texto, FontWeight.SemiBold));
            Cuerpo.Children.Add(UiDron.T(solicitud!.Motivo, 14, UiDron.Muted));
        }

        if (rolSolicitado == "Instructor")
        {
            Cuerpo.Children.Add(UiDron.T("Fichas a cargo", 14, UiDron.Texto, FontWeight.SemiBold));
            var pedidas = solicitud?.FichasACargo ?? new List<int>();

            if (programas.Count == 0)
            {
                Cuerpo.Children.Add(UiDron.T("No se pudo cargar el listado de fichas.", 13, UiDron.Muted));
            }
            else
            {
                var lista = new StackPanel { Spacing = 4 };
                foreach (var programa in programas.OrderBy(p => p.Nombre))
                {
                    var casilla = new CheckBox
                    {
                        Content = $"{programa.Nombre} · Ficha {programa.Ficha}",
                        IsChecked = pedidas.Contains(programa.Id),
                        Tag = programa.Id,
                    };
                    fichas.Add(casilla);
                    lista.Children.Add(casilla);
                }
                var contenedor = new ScrollViewer { MaxHeight = 180, Content = lista };
                Cuerpo.Children.Add(contenedor);
                Cuerpo.Children.Add(UiDron.T("Las marcadas son las que pidió al registrarse. Puedes ajustarlas antes de aprobar.", 12, UiDron.Muted));
            }
        }

        Cuerpo.Children.Add(Campo("Motivo del rechazo", txtMotivo));

        var fila = new WrapPanel { ItemSpacing = 8, LineSpacing = 8, Margin = new Thickness(0, 4, 0, 0) };
        fila.Children.Add(UiDron.Btn("Aprobar solicitud", "primary", Ico.CheckCirculo, true, () => _ = AprobarAsync()));
        fila.Children.Add(UiDron.Btn("Rechazar", "rojo", Ico.X, true, () => _ = RechazarAsync()));
        Cuerpo.Children.Add(fila);
    }

    private async Task AprobarAsync()
    {
        if (trabajando) return;
        MostrarError(null);

        List<int>? elegidas = null;
        if (rolSolicitado == "Instructor" && fichas.Count > 0)
            elegidas = fichas.Where(c => c.IsChecked == true).Select(c => (int)c.Tag!).ToList();

        trabajando = true;
        var r = await UsuariosAdminService.AprobarAsync(usuario.Id, elegidas);
        trabajando = false;

        if (r.Ok) Close();
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo aprobar la solicitud." : r.Mensaje);
    }

    private async Task RechazarAsync()
    {
        if (trabajando) return;
        MostrarError(null);

        var motivo = txtMotivo.Text?.Trim() ?? string.Empty;
        if (motivo.Length == 0) { MostrarError("Escribe el motivo del rechazo."); return; }
        if (motivo.Length > 300) { MostrarError("El motivo no puede superar los 300 caracteres."); return; }

        trabajando = true;
        var r = await UsuariosAdminService.RechazarAsync(usuario.Id, motivo);
        trabajando = false;

        if (r.Ok) Close();
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo rechazar la solicitud." : r.Mensaje);
    }
}
