using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace AgroSoft.Escritorio.Vistas.Roles;

public class RolFormWindow : VentanaModal
{
    private readonly RolSistema? rol;
    private readonly TextBox txtNombre;
    private readonly TextBox txtDescripcion;
    private readonly Button btnGuardar;
    private Button? btnEliminar;
    private bool confirmando;
    private bool trabajando;

    public RolFormWindow(RolSistema? rol) : base(rol == null ? "Nuevo rol" : "Editar rol")
    {
        this.rol = rol;

        txtNombre = Texto("Ej: Auxiliar de campo", rol?.Nombre);
        txtDescripcion = Texto("Para qué sirve este rol...", rol?.Descripcion, true);

        if (rol?.EsSistema == true)
        {
            txtNombre.IsEnabled = false;
            Cuerpo.Children.Add(UiDron.T("Es un rol del sistema: su nombre no se puede cambiar ni el rol eliminar.", 12, UiDron.Muted));
        }

        Cuerpo.Children.Add(Campo("Nombre", txtNombre, true));
        Cuerpo.Children.Add(Campo("Descripción", txtDescripcion));

        btnGuardar = UiDron.Btn(rol == null ? "Crear rol" : "Guardar cambios", "primary", Ico.Check, clic: () => _ = GuardarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnGuardar, btnCancelar));

        if (rol != null && !rol.EsSistema)
        {
            btnEliminar = UiDron.Btn("Eliminar rol", "rojo", Ico.Basura, true, () => _ = EliminarAsync());
            btnEliminar.HorizontalAlignment = HorizontalAlignment.Left;
            btnEliminar.Margin = new Thickness(0, 4, 0, 0);
            Cuerpo.Children.Add(btnEliminar);
        }
    }

    private async Task GuardarAsync()
    {
        if (trabajando) return;
        MostrarError(null);

        var nombre = txtNombre.Text?.Trim() ?? string.Empty;
        var descripcion = txtDescripcion.Text?.Trim() ?? string.Empty;
        if (nombre.Length == 0) { MostrarError("El nombre del rol es obligatorio."); return; }

        trabajando = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Guardando...");

        RespuestaApi<RolSistema> r;
        if (rol == null)
        {
            r = await RolesService.CrearRolAsync(new { nombre, descripcion });
        }
        else if (rol.EsSistema)
        {
            r = await RolesService.ActualizarRolAsync(rol.Id, new { descripcion });
        }
        else
        {
            r = await RolesService.ActualizarRolAsync(rol.Id, new { nombre, descripcion });
        }

        trabajando = false;
        btnGuardar.IsEnabled = true;
        TextoBoton(btnGuardar, rol == null ? "Crear rol" : "Guardar cambios");

        if (r.Ok) Close(true);
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo guardar el rol." : r.Mensaje);
    }

    private async Task EliminarAsync()
    {
        if (trabajando || btnEliminar == null || rol == null) return;
        if (!confirmando)
        {
            confirmando = true;
            TextoBoton(btnEliminar, "Confirmar eliminación");
            return;
        }

        MostrarError(null);
        trabajando = true;
        btnEliminar.IsEnabled = false;
        var r = await RolesService.EliminarRolAsync(rol.Id);
        trabajando = false;
        btnEliminar.IsEnabled = true;

        if (r.Ok)
        {
            Close(true);
            return;
        }

        confirmando = false;
        TextoBoton(btnEliminar, "Eliminar rol");
        MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo eliminar el rol." : r.Mensaje);
    }
}
