using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia.Controls;

namespace AgroSoft.Escritorio.Vistas.Inventario;

public class CatalogoWindow : VentanaModal
{
    private readonly string tipo;
    private readonly TextBox txtNombre = Texto("Nombre");
    private readonly TextBox txtUbicacion = Texto("Ej: Bodega principal");
    private readonly TextBox txtDescripcion = Texto("Descripción (opcional)", multilinea: true);
    private readonly ComboBox cmbTipoInsumo = Opciones(new (string, object?)[] { ("Insumo consumible", "consumible"), ("Herramienta", "herramienta") });
    private readonly Button btnGuardar;
    private bool guardando;

    public CatalogoWindow(string tipo) : base(Titulo(tipo))
    {
        this.tipo = tipo;
        Cuerpo.Children.Add(Campo("Nombre", txtNombre, true));
        if (tipo == "almacen") Cuerpo.Children.Add(Campo("Ubicación", txtUbicacion));
        if (tipo == "categoria") Cuerpo.Children.Add(Campo("Tipo de ítem", cmbTipoInsumo, true));
        if (tipo != "proveedor") Cuerpo.Children.Add(Campo("Descripción", txtDescripcion));

        btnGuardar = UiDron.Btn("Guardar", "primary", Ico.Check, clic: () => _ = GuardarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnGuardar, btnCancelar));
    }

    private static string Titulo(string tipo) => tipo switch
    {
        "almacen" => "Nuevo almacén",
        "categoria" => "Nueva categoría",
        _ => "Nuevo proveedor",
    };

    private static string? Opcional(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    private async Task GuardarAsync()
    {
        if (guardando) return;
        MostrarError(null);
        var nombre = txtNombre.Text?.Trim() ?? string.Empty;
        if (nombre.Length == 0) { MostrarError("Escribe el nombre."); return; }

        guardando = true;
        btnGuardar.IsEnabled = false;
        string? mensaje;
        bool ok;
        switch (tipo)
        {
            case "almacen":
            {
                var r = await InventarioService.CrearAlmacenAsync(nombre, Opcional(txtDescripcion.Text), Opcional(txtUbicacion.Text));
                ok = r.Ok; mensaje = r.Mensaje;
                break;
            }
            case "categoria":
            {
                var r = await InventarioService.CrearCategoriaAsync(nombre, Opcional(txtDescripcion.Text), Valor(cmbTipoInsumo) as string ?? "consumible");
                ok = r.Ok; mensaje = r.Mensaje;
                break;
            }
            default:
            {
                var r = await InventarioService.CrearProveedorAsync(nombre);
                ok = r.Ok; mensaje = r.Mensaje;
                break;
            }
        }
        guardando = false;
        btnGuardar.IsEnabled = true;

        if (ok) Close(true);
        else MostrarError(string.IsNullOrWhiteSpace(mensaje) ? "No se pudo guardar." : mensaje);
    }
}
