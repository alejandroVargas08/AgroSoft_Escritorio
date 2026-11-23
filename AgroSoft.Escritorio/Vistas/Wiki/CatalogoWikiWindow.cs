using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace AgroSoft.Escritorio.Vistas.Wiki;

public class CatalogoWikiWindow : VentanaModal
{
    private readonly string ruta;
    private readonly CatalogoWiki? item;
    private readonly bool conTipo;
    private readonly string entidad;
    private readonly TextBox txtNombre;
    private readonly TextBox txtDescripcion;
    private readonly ComboBox? cmbTipo;
    private readonly Button btnGuardar;
    private Button? btnEliminar;
    private bool confirmando;
    private bool trabajando;

    public CatalogoWikiWindow(string ruta, CatalogoWiki? item, bool conTipo, string entidad) : base(item == null ? $"Nuevo {entidad}" : $"Editar {entidad}")
    {
        this.ruta = ruta;
        this.item = item;
        this.conTipo = conTipo;
        this.entidad = entidad;

        txtNombre = Texto("Nombre", item?.Nombre);
        txtDescripcion = Texto("Descripción", item?.Descripcion, true);

        Cuerpo.Children.Add(Campo("Nombre", txtNombre, true));
        Cuerpo.Children.Add(Campo("Descripción", txtDescripcion, true));

        if (conTipo)
        {
            cmbTipo = Opciones(UiEpa.Tipos.Select(t => (UiEpa.Etiqueta(t), (object?)t)), item?.TipoEpaEnum ?? "ENFERMEDAD");
            Cuerpo.Children.Add(Campo("Clasificación", cmbTipo, true));
        }

        btnGuardar = UiDron.Btn(item == null ? "Crear" : "Guardar cambios", "primary", Ico.Check, clic: () => _ = GuardarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnGuardar, btnCancelar));

        if (item != null)
        {
            btnEliminar = UiDron.Btn("Eliminar", "rojo", Ico.Basura, true, () => _ = EliminarAsync());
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
        if (nombre.Length < 2) { MostrarError("El nombre debe tener al menos 2 caracteres."); return; }

        trabajando = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Guardando...");

        object datos = conTipo
            ? new { nombre, descripcion, tipoEpaEnum = Valor(cmbTipo!) as string ?? "ENFERMEDAD" }
            : new { nombre, descripcion };

        var r = item == null
            ? await WikiService.CrearCatalogoAsync(ruta, datos)
            : await WikiService.ActualizarCatalogoAsync(ruta, item.Id, datos);

        trabajando = false;
        btnGuardar.IsEnabled = true;
        TextoBoton(btnGuardar, item == null ? "Crear" : "Guardar cambios");

        if (r.Ok) Close(true);
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? $"No se pudo guardar el {entidad}." : r.Mensaje);
    }

    private async Task EliminarAsync()
    {
        if (trabajando || btnEliminar == null || item == null) return;
        if (!confirmando)
        {
            confirmando = true;
            TextoBoton(btnEliminar, "Confirmar eliminación");
            return;
        }

        MostrarError(null);
        trabajando = true;
        btnEliminar.IsEnabled = false;
        var r = await WikiService.EliminarCatalogoAsync(ruta, item.Id);
        trabajando = false;
        btnEliminar.IsEnabled = true;

        if (r.Ok)
        {
            Close(true);
            return;
        }

        confirmando = false;
        TextoBoton(btnEliminar, "Eliminar");
        MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? $"No se pudo eliminar el {entidad}." : r.Mensaje);
    }
}
