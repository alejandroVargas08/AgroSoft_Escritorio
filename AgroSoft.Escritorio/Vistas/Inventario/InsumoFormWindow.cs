using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia.Controls;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Inventario;

public class InsumoFormWindow : VentanaModal
{
    private static readonly string[] Presentaciones = { "Bulto", "Bolsa", "Caja", "Frasco", "Galón", "Tarro", "Unidad" };
    private static readonly string[] Unidades = { "kg", "g", "L", "mL", "unidad" };

    private readonly List<CategoriaInsumo> categorias;
    private readonly ComboBox cmbTipo = Opciones(new (string, object?)[] { ("Insumo consumible", "consumible"), ("Herramienta", "herramienta") });
    private readonly TextBox txtNombre = Texto("Ej: Fertilizante NPK 15-15-15");
    private readonly ComboBox cmbCategoria = Opciones(Array.Empty<(string, object?)>());
    private readonly ComboBox cmbAlmacen;
    private readonly ComboBox cmbProveedor;
    private readonly ComboBox cmbPresentacion = Opciones(Presentaciones.Select(p => (p, (object?)p)), "Bulto");
    private readonly TextBox txtCantidadPres = Texto("1", "1");
    private readonly ComboBox cmbUnidad = Opciones(Unidades.Select(u => (u, (object?)u)), "kg");
    private readonly TextBox txtStockInicial = Texto("0", "0");
    private readonly TextBox txtStockMinimo = Texto("0", "0");
    private readonly TextBox txtPrecio = Texto("0", "0");
    private readonly TextBox txtCostoAdq = Texto("0");
    private readonly TextBox txtValorResidual = Texto("0");
    private readonly TextBox txtVidaUtil = Texto("Horas de vida útil");
    private readonly StackPanel extrasHerramienta = new() { Spacing = 12 };
    private readonly Button btnGuardar;
    private bool guardando;

    public InsumoFormWindow(List<Almacen> almacenes, List<CategoriaInsumo> categorias, List<Proveedor> proveedores, string tipoInicial)
        : base("Nuevo ítem de inventario")
    {
        this.categorias = categorias;
        cmbAlmacen = Opciones(almacenes.Select(a => (a.Nombre, (object?)a.Id)));
        cmbProveedor = Opciones(proveedores.Select(p => (p.Nombre, (object?)p.Id)));
        cmbTipo.SelectedIndex = tipoInicial == "herramienta" ? 1 : 0;

        if (almacenes.Count == 0 || proveedores.Count == 0 || categorias.Count == 0)
        {
            Cuerpo.Children.Add(UiDron.Aviso("Primero crea al menos un almacén, una categoría y un proveedor (botones en la parte superior de Inventario).", "error"));
        }

        cmbTipo.SelectionChanged += (_, _) => AlCambiarTipo();
        Cuerpo.Children.Add(Campo("Tipo", cmbTipo, true));
        Cuerpo.Children.Add(Campo("Nombre", txtNombre, true));
        Cuerpo.Children.Add(DosColumnas(Campo("Categoría", cmbCategoria, true), Campo("Almacén", cmbAlmacen, true)));
        Cuerpo.Children.Add(Campo("Proveedor", cmbProveedor, true));
        Cuerpo.Children.Add(DosColumnas(Campo("Presentación", cmbPresentacion, true), Campo("Cantidad por presentación", txtCantidadPres, true)));
        Cuerpo.Children.Add(DosColumnas(Campo("Unidad", cmbUnidad, true), Campo("Precio por presentación ($)", txtPrecio, true)));
        Cuerpo.Children.Add(DosColumnas(Campo("Stock inicial (presentaciones)", txtStockInicial, true), Campo("Stock mínimo (en la unidad)", txtStockMinimo, true)));

        extrasHerramienta.Children.Add(DosColumnas(Campo("Costo de adquisición ($)", txtCostoAdq), Campo("Valor residual ($)", txtValorResidual)));
        extrasHerramienta.Children.Add(Campo("Vida útil (horas)", txtVidaUtil));
        Cuerpo.Children.Add(extrasHerramienta);

        btnGuardar = UiDron.Btn("Guardar", "primary", Ico.Check, clic: () => _ = GuardarAsync());
        var btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: () => Close(false));
        Cuerpo.Children.Add(Botones(btnGuardar, btnCancelar));

        AlCambiarTipo();
    }

    private bool EsHerramienta => VentanaModal.Valor(cmbTipo) as string == "herramienta";

    private void AlCambiarTipo()
    {
        extrasHerramienta.IsVisible = EsHerramienta;
        var tipo = EsHerramienta ? "herramienta" : "consumible";
        cmbCategoria.Items.Clear();
        foreach (var c in categorias.Where(c => c.TipoInsumo == tipo))
        {
            cmbCategoria.Items.Add(new ComboBoxItem { Content = c.Nombre, Tag = c.Id });
        }
        cmbCategoria.SelectedIndex = cmbCategoria.ItemCount > 0 ? 0 : -1;
    }

    private async Task GuardarAsync()
    {
        if (guardando) return;
        MostrarError(null);

        var nombre = txtNombre.Text?.Trim() ?? string.Empty;
        var categoriaId = Valor(cmbCategoria) as int?;
        var almacenId = Valor(cmbAlmacen) as int?;
        var proveedorId = Valor(cmbProveedor) as int?;
        var cantidad = Numero(txtCantidadPres.Text);
        var stockPres = Numero(txtStockInicial.Text);
        var minimo = Numero(txtStockMinimo.Text);
        var precio = Numero(txtPrecio.Text);

        if (nombre.Length == 0) { MostrarError("Escribe el nombre."); return; }
        if (categoriaId == null || almacenId == null || proveedorId == null) { MostrarError("Elige categoría, almacén y proveedor."); return; }
        if (cantidad is null or <= 0) { MostrarError("La cantidad por presentación debe ser mayor a 0."); return; }
        if (stockPres is null or < 0 || minimo is null or < 0 || precio is null or < 0) { MostrarError("Revisa que stock y precio sean números válidos."); return; }

        var herramienta = EsHerramienta;
        var presentacion = Valor(cmbPresentacion) as string ?? "Unidad";
        var unidad = Valor(cmbUnidad) as string ?? "unidad";

        guardando = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Guardando...");

        // La unidad de uso es la misma de la presentación, y el factor es la cantidad
        // que trae cada presentación (un bulto de 50 kg => 50 unidades de uso).
        var r = await InventarioService.CrearInsumoAsync(new
        {
            nombre,
            presentacionTipo = presentacion,
            presentacionCantidad = cantidad.Value,
            presentacionUnidad = unidad,
            unidadUso = unidad,
            factorConversionUso = cantidad.Value,
            stockPresentacion = stockPres.Value,
            stockUso = Math.Round(stockPres.Value * cantidad.Value, 4),
            stockMinimo = minimo.Value,
            precioUnitarioPresentacion = precio.Value,
            precioUnitarioUso = Math.Round(precio.Value / cantidad.Value, 4),
            almacenId = almacenId.Value,
            proveedorId = proveedorId.Value,
            categoriaId = categoriaId.Value,
            tipoInsumo = herramienta ? "herramienta" : "consumible",
            costoAdquisicion = herramienta ? Numero(txtCostoAdq.Text) : null,
            valorResidual = herramienta ? Numero(txtValorResidual.Text) : null,
            vidaUtilHoras = herramienta ? Numero(txtVidaUtil.Text) : null,
            creadoPorUsuarioId = SesionActual.Usuario?.Id,
        });

        guardando = false;
        btnGuardar.IsEnabled = true;
        TextoBoton(btnGuardar, "Guardar");
        if (r.Ok) Close(true);
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo guardar." : r.Mensaje);
    }
}
