using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Usuarios;

public class NuevoUsuarioWindow : VentanaModal
{
    private readonly TextBox txtNombre = Texto("Nombre");
    private readonly TextBox txtApellido = Texto("Apellido");
    private readonly TextBox txtCorreo = Texto("correo@ejemplo.com");
    private readonly TextBox txtIdentificacion = Texto("Número de identificación");
    private readonly TextBox txtTelefono = Texto("Teléfono (opcional)");
    private readonly ComboBox cmbRol;
    private readonly ComboBox cmbFicha;
    private readonly Button btnGuardar;
    private bool guardando;

    public NuevoUsuarioWindow(List<RolSistema> roles, List<FichaFormacion> programas) : base("Nuevo usuario")
    {
        var opcionesRol = new List<(string, object?)> { ("Selecciona un rol", null) };
        opcionesRol.AddRange(roles.OrderBy(r => r.Nombre).Select(r => (r.Nombre, (object?)r.Id)));
        cmbRol = Opciones(opcionesRol);

        var opcionesFicha = new List<(string, object?)> { ("Sin ficha", null) };
        opcionesFicha.AddRange(programas.OrderBy(p => p.Nombre).Select(p => ($"{p.Nombre} · Ficha {p.Ficha}", (object?)p.Id)));
        cmbFicha = Opciones(opcionesFicha);

        Cuerpo.Children.Add(DosColumnas(Campo("Nombre", txtNombre, true), Campo("Apellido", txtApellido, true)));
        Cuerpo.Children.Add(Campo("Correo", txtCorreo, true));
        Cuerpo.Children.Add(DosColumnas(Campo("Identificación", txtIdentificacion, true), Campo("Teléfono", txtTelefono)));
        Cuerpo.Children.Add(DosColumnas(Campo("Rol", cmbRol, true), Campo("Ficha", cmbFicha)));
        Cuerpo.Children.Add(UiDron.T("El usuario queda activo de inmediato y recibe una contraseña temporal que verás una sola vez.", 12, UiDron.Muted));

        btnGuardar = UiDron.Btn("Crear usuario", "primary", Ico.Check, clic: () => _ = GuardarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnGuardar, btnCancelar));
    }

    private async Task GuardarAsync()
    {
        if (guardando) return;
        MostrarError(null);

        var nombre = txtNombre.Text?.Trim() ?? string.Empty;
        var apellido = txtApellido.Text?.Trim() ?? string.Empty;
        var correo = txtCorreo.Text?.Trim() ?? string.Empty;
        var identificacion = txtIdentificacion.Text?.Trim() ?? string.Empty;
        var telefono = txtTelefono.Text?.Trim();
        var rolId = Valor(cmbRol) as int?;

        if (nombre.Length == 0) { MostrarError("El nombre es obligatorio."); return; }
        if (apellido.Length == 0) { MostrarError("El apellido es obligatorio."); return; }
        if (!correo.Contains('@') || correo.StartsWith('@') || correo.EndsWith('@')) { MostrarError("Escribe un correo válido."); return; }
        if (identificacion.Length == 0) { MostrarError("La identificación es obligatoria."); return; }
        if (rolId == null) { MostrarError("Selecciona un rol."); return; }

        guardando = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Creando...");

        var r = await UsuariosAdminService.CrearAsync(new
        {
            nombre,
            apellido,
            correo,
            identificacion,
            telefono = string.IsNullOrEmpty(telefono) ? null : telefono,
            rolId,
            programaFormacionId = Valor(cmbFicha) as int?,
        });

        guardando = false;
        btnGuardar.IsEnabled = true;
        TextoBoton(btnGuardar, "Crear usuario");

        if (!r.Ok || r.Dato == null)
        {
            MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo crear el usuario." : r.Mensaje);
            return;
        }

        MostrarCredenciales(r.Dato);
    }

    private void MostrarCredenciales(CreacionUsuario creacion)
    {
        Cuerpo.Children.Clear();

        Cuerpo.Children.Add(UiDron.T("Usuario creado", 16, "#047857", FontWeight.SemiBold));
        Cuerpo.Children.Add(UiDron.T(
            $"{creacion.Usuario?.NombreCompleto} ya puede iniciar sesión con {creacion.Usuario?.Correo}. " +
            "Entrégale esta contraseña temporal: no se vuelve a mostrar.", 14, UiDron.Muted));

        var clave = Texto(string.Empty, creacion.ContrasenaTemporal);
        clave.IsReadOnly = true;
        Cuerpo.Children.Add(Campo("Contraseña temporal", clave));

        var listo = UiDron.Btn("Listo", "primary", Ico.Check, clic: () => Close(true));
        listo.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
        listo.Margin = new Thickness(0, 8, 0, 0);
        Cuerpo.Children.Add(listo);
    }
}
