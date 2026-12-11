using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Inventario;

public static class IcoInventario
{
    public const string Caja = "Package";
    public const string Entrada = "ArrowDownToLine";
    public const string Salida = "ArrowUpFromLine";

    /// <summary>Icono y color del insumo según su nombre y categoría, como en la web.</summary>
    public static (string Icono, string Fondo, string Tinta) DeInsumo(string nombre, string categoria, bool herramienta)
    {
        var t = AgroSoft.Escritorio.Vistas.Actividades.UiActividad.Normalizar($"{nombre} {categoria}");
        bool Tiene(params string[] claves) => claves.Any(t.Contains);
        return Tiene("tijera") ? ("Scissors", "#FFF3E0", "#F16C07")
            : Tiene("guadana", "desbrozadora") ? ("Axe", "#FFF3E0", "#F16C07")
            : Tiene("abono", "compost", "organic") ? ("Shovel", "#FEF3C7", "#92400E")
            : Tiene("fertiliz", "nutri", "foliar") ? ("Package", "#D1FAE5", "#047857")
            : Tiene("fungic", "insectic", "herbic", "plaguic", "pestic", "agroquim") ? ("SprayCan", "#EDE9FE", "#6D28D9")
            : Tiene("semilla", "colino", "plantula") ? ("Bean", "#FEF3C7", "#B45309")
            : Tiene("riego", "manguera", "gotero", "agua") ? ("Droplets", "#E0F2FE", "#0369A1")
            : Tiene("combustible", "gasolina", "aceite") ? ("Fuel", "#F1F5F9", "#334155")
            : herramienta ? ("Wrench", "#FFF3E0", "#F16C07")
            : ("FlaskConical", "#EBF3ED", "#2D7A3E");
    }
}

public class InventarioView : UserControl
{
    private static readonly CultureInfo Colombia = new("es-CO");

    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel barra = new() { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 16) };
    private readonly StackPanel lista = new();
    private readonly TextBox txtBusqueda = VentanaModal.Texto("Buscar por nombre...");
    private readonly bool puedeGestionar;

    private List<Insumo> insumos = new();
    private List<MovimientoInsumo> movimientos = new();
    private List<Almacen> almacenes = new();
    private List<CategoriaInsumo> categorias = new();
    private List<Proveedor> proveedores = new();

    private string pestana = "Insumos";
    private string busqueda = string.Empty;
    private int? filtroAlmacen;
    private bool soloBajoStock;
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public InventarioView()
    {
        Content = raiz;
        puedeGestionar = SesionActual.Usuario is { Rol: RolUsuario.Administrador or RolUsuario.Instructor };

        txtBusqueda.Width = 280;
        txtBusqueda.PropertyChanged += (_, e) =>
        {
            if (e.Property != TextBox.TextProperty) return;
            busqueda = txtBusqueda.Text ?? string.Empty;
            PintarLista();
        };

        DetachedFromVisualTree += (_, _) => visible = false;
        ArmarFiltros();
        Pintar();
        _ = CargarAsync();
    }
    

    private async Task CargarAsync()
    {
        var tInsumos = InventarioService.InsumosAsync();
        var tMovimientos = InventarioService.MovimientosAsync();
        var tAlmacenes = InventarioService.AlmacenesAsync();
        var tCategorias = InventarioService.CategoriasAsync();
        var tProveedores = InventarioService.ProveedoresAsync();

        var rInsumos = await tInsumos;
        var rMovimientos = await tMovimientos;
        var rAlmacenes = await tAlmacenes;
        var rCategorias = await tCategorias;
        var rProveedores = await tProveedores;

        insumos = rInsumos.Dato ?? new List<Insumo>();
        movimientos = rMovimientos.Dato ?? new List<MovimientoInsumo>();
        almacenes = rAlmacenes.Dato ?? new List<Almacen>();
        categorias = rCategorias.Dato ?? new List<CategoriaInsumo>();
        proveedores = rProveedores.Dato ?? new List<Proveedor>();

        var falla = new[] { rInsumos.Ok ? null : rInsumos.Mensaje, rMovimientos.Ok ? null : rMovimientos.Mensaje,
            rAlmacenes.Ok ? null : rAlmacenes.Mensaje, rCategorias.Ok ? null : rCategorias.Mensaje,
            rProveedores.Ok ? null : rProveedores.Mensaje }.FirstOrDefault(m => m != null);
        error = falla == null ? null : string.IsNullOrWhiteSpace(falla) ? "No se pudo cargar el inventario." : falla;

        cargando = false;
        if (!visible) return;
        ArmarFiltros();
        Pintar();
    }

    private void Recargar()
    {
        cargando = true;
        _ = CargarAsync();
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;
    

    private async Task NuevoInsumoAsync()
    {
        if (Ventana() is not Window ventana) return;
        var tipo = pestana == "Herramientas" ? "herramienta" : "consumible";
        var guardado = await new InsumoFormWindow(almacenes, categorias, proveedores, tipo).ShowDialog<bool>(ventana);
        if (guardado) Recargar();
    }

    private async Task NuevoCatalogoAsync(string tipo)
    {
        if (Ventana() is not Window ventana) return;
        var guardado = await new CatalogoWindow(tipo).ShowDialog<bool>(ventana);
        if (guardado) Recargar();
    }

    private async Task MoverAsync(Insumo insumo, string tipo)
    {
        if (Ventana() is not Window ventana) return;
        var guardado = await new MovimientoWindow(insumo, tipo).ShowDialog<bool>(ventana);
        if (guardado) Recargar();
    }
    
    private void ArmarFiltros()
    {
        barra.Children.Clear();
        barra.Children.Add(txtBusqueda);

        var opciones = new List<(string, object?)> { ("Todos los almacenes", null) };
        opciones.AddRange(almacenes.Select(a => (a.Nombre, (object?)a.Id)));
        var combo = VentanaModal.Opciones(opciones, filtroAlmacen);
        combo.Width = 220;
        combo.SelectionChanged += (_, _) =>
        {
            filtroAlmacen = VentanaModal.Valor(combo) as int?;
            PintarLista();
        };
        barra.Children.Add(combo);

        var chk = new CheckBox { Content = "Solo stock bajo", IsChecked = soloBajoStock, VerticalAlignment = VerticalAlignment.Center };
        chk.IsCheckedChanged += (_, _) =>
        {
            soloBajoStock = chk.IsChecked == true;
            PintarLista();
        };
        barra.Children.Add(chk);
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        var acciones = new List<Control>();
        if (puedeGestionar)
        {
            acciones.Add(UiDron.Btn("Almacén", "ghost", Ico.Mas, true, () => _ = NuevoCatalogoAsync("almacen")));
            acciones.Add(UiDron.Btn("Categoría", "ghost", Ico.Mas, true, () => _ = NuevoCatalogoAsync("categoria")));
            acciones.Add(UiDron.Btn("Proveedor", "ghost", Ico.Mas, true, () => _ = NuevoCatalogoAsync("proveedor")));
            acciones.Add(UiDron.Btn("Nuevo ítem", "primary", Ico.Mas, clic: () => _ = NuevoInsumoAsync()));
        }
        var cabecera = UiDron.Cabecera("Inventario", "Insumos, herramientas y movimientos de bodega", null, acciones.ToArray());
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        raiz.Children.Add(Resumen());

        var segmentos = UiCultivo.Segmentos(new[] { "Insumos", "Herramientas", "Movimientos" }, pestana, elegida =>
        {
            pestana = elegida;
            Pintar();
        });
        segmentos.Margin = new Thickness(0, 0, 0, 20);
        raiz.Children.Add(segmentos);

        if (error != null)
        {
            var t = UiDron.T(error, 14, "#DC2626");
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }
        if (cargando)
        {
            var t = UiDron.T("Cargando inventario...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        barra.IsVisible = pestana != "Movimientos";
        raiz.Children.Add(barra);
        raiz.Children.Add(lista);
        PintarLista();
    }

    private Control Resumen()
    {
        var consumibles = insumos.Count(i => i.TipoInsumo == "consumible");
        var herramientas = insumos.Count(i => i.TipoInsumo == "herramienta");
        var bajos = insumos.Count(i => i.BajoStock && i.Estado != "de_baja");
        var valor = insumos.Sum(i => i.ValorInventario);

        var grid = UiDron.Rejilla(4, 12, new Control[]
        {
            UiDron.StatCard(IcoInventario.Caja, "Insumos", UiDron.T(consumibles.ToString(), 20, UiDron.Texto, FontWeight.Bold)),
            UiDron.StatCard(IcoInventario.Caja, "Herramientas", UiDron.T(herramientas.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "amber"),
            UiDron.StatCard(Ico.Alerta, "Stock bajo", UiDron.T(bajos.ToString(), 20, UiDron.Texto, FontWeight.Bold),
                bajos > 0 ? "Por reponer" : "Todo en orden", bajos > 0 ? "red" : "emerald"),
            UiDron.StatCard(Ico.Barras, "Valor del inventario", UiDron.T(UiCultivo.Pesos(valor), 20, UiDron.Texto, FontWeight.Bold), null, "blue"),
        });
        grid.Margin = new Thickness(0, 0, 0, 24);
        return grid;
    }

    private void PintarLista()
    {
        lista.Children.Clear();
        if (pestana == "Movimientos")
        {
            PintarMovimientos();
            return;
        }

        var esHerramienta = pestana == "Herramientas";
        var items = Filtrados(esHerramienta ? "herramienta" : "consumible").ToList();

        var conteo = UiDron.T($"{items.Count} {(esHerramienta ? "herramienta" : "insumo")}{(items.Count != 1 ? "s" : string.Empty)}", 14, UiDron.Muted);
        conteo.Margin = new Thickness(0, 0, 0, 12);
        lista.Children.Add(conteo);

        if (!cargando && items.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio(IcoInventario.Caja, "No hay resultados",
                insumos.Count == 0 ? "Aún no hay ítems. Crea un almacén, una categoría y un proveedor, y luego registra el primero."
                                   : "Prueba cambiando la búsqueda o los filtros."));
            return;
        }

        List<Control[]> filas;
        string[] columnas;
        if (esHerramienta)
        {
            columnas = new[] { "Herramienta", "Categoría", "Almacén", "Disponibles", "Horas de uso", "Depreciación", "Estado", "Acciones" };
            filas = items.Select(i => new Control[]
            {
                UiCultivo.Celda(i.Nombre, UiDron.Texto, FontWeight.SemiBold),
                UiCultivo.Celda(NombreCategoria(i.CategoriaId)),
                UiCultivo.Celda(NombreAlmacen(i.AlmacenId)),
                UiCultivo.Celda($"{UiCultivo.Numero(i.StockUso, 2)} {i.UnidadUso}", UiDron.Texto, FontWeight.Bold),
                UiCultivo.Celda(i.VidaUtilHoras is double vida
                    ? $"{UiCultivo.Numero(i.HorasUsadas ?? 0, 1)} / {UiCultivo.Numero(vida)} h" : "—"),
                UiCultivo.Celda(i.DepreciacionAcumulada is double dep ? UiCultivo.Pesos(dep) : "—"),
                BadgeStock(i),
                Acciones(i),
            }).ToList();
        }
        else
        {
            columnas = new[] { "Insumo", "Categoría", "Almacén", "Stock", "Mínimo", "Reservado", "Valor", "Estado", "Acciones" };
            filas = items.Select(i => new Control[]
            {
                UiCultivo.Celda(i.Nombre, UiDron.Texto, FontWeight.SemiBold),
                UiCultivo.Celda(NombreCategoria(i.CategoriaId)),
                UiCultivo.Celda(NombreAlmacen(i.AlmacenId)),
                UiCultivo.Celda($"{UiCultivo.Numero(i.StockUso, 2)} {i.UnidadUso}", UiDron.Texto, FontWeight.Bold),
                UiCultivo.Celda($"{UiCultivo.Numero(i.StockMinimo, 2)} {i.UnidadUso}"),
                UiCultivo.Celda(UiCultivo.Numero(i.StockReservado, 2)),
                UiCultivo.Celda(UiCultivo.Pesos(i.ValorInventario)),
                BadgeStock(i),
                Acciones(i),
            }).ToList();
        }

        var anchos = string.Join(",", columnas.Select((_, n) => n == columnas.Length - 1 ? "*" : "Auto"));
        lista.Children.Add(UiCultivo.Tabla(columnas, anchos, filas));
    }

    private void PintarMovimientos()
    {
        var ordenados = movimientos.OrderByDescending(m => m.Fecha ?? string.Empty).Take(300).ToList();
        var conteo = UiDron.T($"{movimientos.Count} movimiento{(movimientos.Count != 1 ? "s" : string.Empty)}", 14, UiDron.Muted);
        conteo.Margin = new Thickness(0, 0, 0, 12);
        lista.Children.Add(conteo);

        if (!cargando && ordenados.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio(IcoInventario.Entrada, "Sin movimientos", "Aún no hay entradas ni salidas registradas."));
            return;
        }

        var porId = insumos.ToDictionary(i => i.Id);
        var filas = ordenados.Select(m =>
        {
            porId.TryGetValue(m.InsumoId, out var insumo);
            var quien = m.Usuario != null ? $"{m.Usuario.Nombre} {m.Usuario.Apellido}".Trim() : "—";
            return new Control[]
            {
                UiCultivo.Celda(UiCultivo.Fecha(m.Fecha)),
                UiCultivo.Celda(insumo?.Nombre ?? $"Ítem #{m.InsumoId}", UiDron.Texto, FontWeight.SemiBold),
                BadgeMovimiento(m.Tipo),
                UiCultivo.Celda($"{UiCultivo.Numero(m.CantidadUso, 2)} {insumo?.UnidadUso}", UiDron.Texto, FontWeight.Bold),
                UiCultivo.Celda(UiCultivo.Pesos(m.CostoTotal)),
                UiCultivo.Celda(quien),
                UiCultivo.Celda(string.IsNullOrWhiteSpace(m.Descripcion) ? "—" : m.Descripcion, max: 260),
            };
        }).ToList();

        lista.Children.Add(UiCultivo.Tabla(
            new[] { "Fecha", "Ítem", "Tipo", "Cantidad", "Costo total", "Responsable", "Detalle" },
            "Auto,Auto,Auto,Auto,Auto,Auto,*", filas));
    }

    private IEnumerable<Insumo> Filtrados(string tipo)
    {
        var q = Normalizar(busqueda);
        return insumos
            .Where(i => i.TipoInsumo == tipo
                && (filtroAlmacen == null || i.AlmacenId == filtroAlmacen)
                && (!soloBajoStock || i.BajoStock)
                && (q.Length == 0 || Normalizar(i.Nombre).Contains(q)))
            .OrderBy(i => i.Nombre, StringComparer.Create(Colombia, true));
    }

    private static string Normalizar(string? texto)
    {
        var d = (texto ?? string.Empty).Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        return new string(d.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }

    private string NombreAlmacen(int id) => almacenes.FirstOrDefault(a => a.Id == id)?.Nombre ?? "—";
    private string NombreCategoria(int id) => categorias.FirstOrDefault(c => c.Id == id)?.Nombre ?? "—";

    private Control Acciones(Insumo i)
    {
        if (!puedeGestionar || i.Estado == "de_baja") return new StackPanel();
        return UiDron.Fila(6,
            UiDron.Btn("Entrada", "ghost", IcoInventario.Entrada, true, () => _ = MoverAsync(i, "entrada")),
            UiDron.Btn("Salida", "ghost", IcoInventario.Salida, true, () => _ = MoverAsync(i, "salida")));
    }

    private static Border BadgeStock(Insumo i)
    {
        if (i.Estado == "de_baja") return UiDron.Badge("De baja", UiDron.MutedFondo, UiDron.Muted);
        if (i.Estado == "inactivo") return UiDron.Badge("Inactivo", UiDron.MutedFondo, UiDron.Muted);
        if (i.StockUso <= 0) return UiDron.Badge("Agotado", "#FEE2E2", "#B91C1C");
        if (i.BajoStock) return UiDron.Badge("Stock bajo", "#FFF3E0", "#F16C07");
        return UiDron.Badge("Disponible", "#569058", "#FFFFFF");
    }

    private static Border BadgeMovimiento(string tipo) => tipo switch
    {
        "entrada" => UiDron.Badge("Entrada", "#569058", "#FFFFFF", IcoInventario.Entrada),
        "salida" => UiDron.Badge("Salida", "#FEE2E2", "#B91C1C", IcoInventario.Salida),
        "traslado" => UiDron.Badge("Traslado", "#DBEAFE", "#1D4ED8"),
        "ajuste" => UiDron.Badge("Ajuste", UiDron.MutedFondo, UiDron.Muted),
        _ => UiDron.Badge(tipo, UiDron.MutedFondo, UiDron.Muted),
    };
}
