using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Usuarios;

public class UsuarioDetalleWindow : VentanaModal
{
    private readonly UsuarioAdmin usuario;
    private readonly ComboBox cmbRol;
    private readonly ComboBox cmbFicha;
    private readonly ComboBox cmbEstado;
    private readonly TextBox txtContrasena = Texto("Nueva contraseña (opcional, mínimo 8 caracteres)");
    private readonly TextBlock lblOk = UiDron.T(string.Empty, 13, "#047857", FontWeight.Medium);
    private readonly StackPanel zonaClave = new() { Spacing = 8 };
    private readonly Button? btnEliminar;
    private bool confirmando;
    private bool trabajando;

    public UsuarioDetalleWindow(UsuarioAdmin usuario, List<RolSistema> roles, List<FichaFormacion> programas, bool esYo) : base(usuario.NombreCompleto)
    {
        this.usuario = usuario;
        Width = 640;

        string Texto(string? valor) => string.IsNullOrWhiteSpace(valor) ? "—" : valor;

        Cuerpo.Children.Add(UiDron.Fila(8, UiUsuario.Rol(UiUsuario.NombreRol(roles, usuario.RolId)), UiUsuario.Estado(usuario.Estado)));

        Cuerpo.Children.Add(UiDron.Rejilla(2, 8, new Control[]
        {
            UiDron.Dato("Correo", Texto(usuario.Correo)),
            UiDron.Dato("Identificación", Texto(usuario.Identificacion)),
            UiDron.Dato("Teléfono", Texto(usuario.Telefono)),
            UiDron.Dato("Ficha", UiUsuario.NombreFicha(programas, usuario.ProgramaFormacionId, usuario.IdFicha)),
            UiDron.Dato("Último ingreso", UiUsuario.Ingreso(usuario.UltimoIngreso)),
            UiDron.Dato("Registrado", UiCultivo.Fecha(usuario.CreadoEn)),
        }));

        if (!string.IsNullOrWhiteSpace(usuario.Solicitud?.MotivoRechazo))
        {
            Cuerpo.Children.Add(UiDron.T("Motivo del rechazo", 14, UiDron.Texto, FontWeight.SemiBold));
            Cuerpo.Children.Add(UiDron.T(usuario.Solicitud!.MotivoRechazo, 14, UiDron.Muted));
        }

        lblOk.IsVisible = false;
        Cuerpo.Children.Add(lblOk);

        var opcionesRol = roles.OrderBy(r => r.Nombre).Select(r => (r.Nombre, (object?)r.Id)).ToList();
        cmbRol = Opciones(opcionesRol, usuario.RolId);
        var btnRol = UiDron.Btn("Guardar", "primary", null, true, () => _ = GuardarRolAsync());
        Cuerpo.Children.Add(Campo("Rol", Combinar(cmbRol, btnRol)));

        var opcionesFicha = new List<(string, object?)> { ("Sin ficha", null) };
        opcionesFicha.AddRange(programas.OrderBy(p => p.Nombre).Select(p => ($"{p.Nombre} · Ficha {p.Ficha}", (object?)p.Id)));
        cmbFicha = Opciones(opcionesFicha, usuario.ProgramaFormacionId);
        var btnFicha = UiDron.Btn("Guardar", "primary", null, true, () => _ = GuardarFichaAsync());
        Cuerpo.Children.Add(Campo("Ficha", Combinar(cmbFicha, btnFicha)));

        var estados = new List<string> { "activo", "inactivo", "suspendido" };
        if (!estados.Contains(usuario.Estado)) estados.Add(usuario.Estado);
        cmbEstado = Opciones(estados.Select(e => (UiUsuario.EtiquetaEstado(e), (object?)e)), usuario.Estado);
        var btnEstado = UiDron.Btn("Guardar", "primary", null, true, () => _ = GuardarEstadoAsync());
        Cuerpo.Children.Add(Campo("Estado de la cuenta", Combinar(cmbEstado, btnEstado)));

        var btnClave = UiDron.Btn("Restablecer", "ghost", null, true, () => _ = RestablecerAsync());
        zonaClave.Children.Add(Combinar(txtContrasena, btnClave));
        Cuerpo.Children.Add(Campo("Contraseña", zonaClave));

        if (esYo)
        {
            Cuerpo.Children.Add(UiDron.T("Esta es tu propia cuenta: no puedes eliminarla.", 12, UiDron.Muted));
            return;
        }

        btnEliminar = UiDron.Btn("Eliminar usuario", "rojo", Ico.Basura, true, () => _ = EliminarAsync());
        btnEliminar.HorizontalAlignment = HorizontalAlignment.Left;
        btnEliminar.Margin = new Thickness(0, 8, 0, 0);
        Cuerpo.Children.Add(btnEliminar);
    }

    private static Grid Combinar(Control entrada, Control boton)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        entrada.Margin = new Thickness(0, 0, 8, 0);
        grid.Children.Add(entrada);
        Grid.SetColumn(boton, 1);
        grid.Children.Add(boton);
        return grid;
    }

    private void Exito(string mensaje)
    {
        lblOk.Text = mensaje;
        lblOk.IsVisible = true;
    }

    private async Task Ejecutar(string errorPorDefecto, string exito, System.Func<Task<(bool Ok, string Mensaje)>> accion)
    {
        if (trabajando) return;
        MostrarError(null);
        lblOk.IsVisible = false;
        trabajando = true;
        var (ok, mensaje) = await accion();
        trabajando = false;
        if (ok) Exito(exito);
        else MostrarError(string.IsNullOrWhiteSpace(mensaje) ? errorPorDefecto : mensaje);
    }

    private Task GuardarRolAsync() => Ejecutar("No se pudo cambiar el rol.", "Rol actualizado.", async () =>
    {
        if (Valor(cmbRol) is not int rolId) return (false, "Selecciona un rol.");
        var r = await UsuariosAdminService.CambiarRolAsync(usuario.Id, rolId);
        return (r.Ok, r.Mensaje);
    });

    private Task GuardarFichaAsync() => Ejecutar("No se pudo cambiar la ficha.", "Ficha actualizada.", async () =>
    {
        var r = await UsuariosAdminService.CambiarProgramaAsync(usuario.Id, Valor(cmbFicha) as int?);
        return (r.Ok, r.Mensaje);
    });

    private Task GuardarEstadoAsync() => Ejecutar("No se pudo cambiar el estado.", "Estado actualizado.", async () =>
    {
        if (Valor(cmbEstado) is not string estado) return (false, "Selecciona un estado.");
        var r = await UsuariosAdminService.CambiarEstadoAsync(usuario.Id, estado);
        return (r.Ok, r.Mensaje);
    });

    private async Task RestablecerAsync()
    {
        if (trabajando) return;
        MostrarError(null);
        lblOk.IsVisible = false;

        var nueva = txtContrasena.Text?.Trim();
        if (!string.IsNullOrEmpty(nueva) && nueva.Length < 8)
        {
            MostrarError("La contraseña debe tener al menos 8 caracteres.");
            return;
        }

        trabajando = true;
        var r = await UsuariosAdminService.RestablecerContrasenaAsync(usuario.Id, string.IsNullOrEmpty(nueva) ? null : nueva);
        trabajando = false;

        if (!r.Ok)
        {
            MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo restablecer la contraseña." : r.Mensaje);
            return;
        }

        txtContrasena.Text = string.Empty;
        var temporal = r.Dato?.ContrasenaTemporal;
        if (string.IsNullOrEmpty(temporal))
        {
            Exito("Contraseña actualizada.");
            return;
        }

        Exito("Contraseña restablecida. Entrégala al usuario: no se vuelve a mostrar.");
        var clave = Texto(string.Empty, temporal);
        clave.IsReadOnly = true;
        zonaClave.Children.Add(clave);
    }

    private async Task EliminarAsync()
    {
        if (trabajando || btnEliminar == null) return;
        if (!confirmando)
        {
            confirmando = true;
            TextoBoton(btnEliminar, "Confirmar eliminación");
            return;
        }

        MostrarError(null);
        trabajando = true;
        btnEliminar.IsEnabled = false;
        var r = await UsuariosAdminService.EliminarAsync(usuario.Id);
        trabajando = false;
        btnEliminar.IsEnabled = true;

        if (r.Ok)
        {
            Close();
            return;
        }

        confirmando = false;
        TextoBoton(btnEliminar, "Eliminar usuario");
        MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo eliminar el usuario." : r.Mensaje);
    }
}
