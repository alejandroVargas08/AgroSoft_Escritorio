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
    
    // La web no tiene filtros por almacén ni casilla de stock bajo: solo el buscador
    private void ArmarFiltros() { }

    private void Pintar()
    {
        raiz.Children.Clear();

        Control[] acciones = puedeGestionar
            ? new Control[] { UiDron.Btn("Nuevo Insumo", "primary", Ico.Mas, clic: () => _ = NuevoInsumoAsync()) }
            : Array.Empty<Control>();
        var cabecera = UiDron.Cabecera("Inventario", "Insumos, herramientas y almacenes", null, acciones);
        cabecera.Margin = new Thickness(0, 0, 0, 20);
        raiz.Children.Add(cabecera);

        // Aviso rojo con los ítems bajo el mínimo, como la web
        var bajos = insumos.Where(EsBajo).ToList();
        if (bajos.Count > 0)
        {
            raiz.Children.Add(new Border
            {
                Background = UiDron.C("#FEF2F2"),
                BorderBrush = UiDron.C("#FECACA"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 16),
                Child = UiDron.Fila(8, UiDron.I("CircleExclamationPoint", "#EF4444", 16),
                    UiDron.T($"{bajos.Count} item(s) bajo el stock mínimo: {string.Join(", ", bajos.Select(i => i.Nombre))}", 14, "#B91C1C", FontWeight.Medium)),
            });
        }

        if (error != null)
        {
            var t = UiDron.T(error, 14, "#DC2626");
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        var segmentos = UiCultivo.Segmentos(new[] { "Insumos", "Almacenes", "Movimientos" }, pestana, elegida =>
        {
            pestana = elegida;
            Pintar();
        });
        segmentos.Margin = new Thickness(0, 0, 0, 16);
        raiz.Children.Add(segmentos);

        if (pestana == "Insumos")
        {
            txtBusqueda.PlaceholderText = "Buscar insumos...";
            txtBusqueda.Width = double.NaN;
            txtBusqueda.Margin = new Thickness(0, 0, 0, 12);
            raiz.Children.Add(txtBusqueda);
        }
        raiz.Children.Add(lista);
        PintarLista();
    }

    // Igual que la web: bajo cuando lo disponible no pasa del mínimo
    private static bool EsBajo(Insumo i) => i.Estado != "de_baja" && i.StockDisponible <= i.StockMinimo;

    private void PintarLista()
    {
        lista.Children.Clear();
        if (cargando)
        {
            lista.Children.Add(UiDron.T("Cargando inventario...", 14, UiDron.Muted));
            return;
        }
        switch (pestana)
        {
            case "Almacenes": PintarAlmacenes(); return;
            case "Movimientos": PintarMovimientos(); return;
        }

        var q = Normalizar(busqueda);
        var items = insumos
            .Where(i => q.Length == 0 || Normalizar(i.Nombre).Contains(q))
            .OrderBy(i => i.Nombre, StringComparer.Create(Colombia, true))
            .ToList();
        if (items.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio("FlaskConical", "Sin insumos",
                busqueda.Length > 0 ? "Ningún insumo coincide con la búsqueda" : "Aún no hay insumos en el inventario"));
            return;
        }

        var panel = new StackPanel { Spacing = 12 };
        foreach (var i in items) panel.Children.Add(TarjetaInsumo(i));
        lista.Children.Add(panel);
    }

    private static Control Celdita(string etiqueta, string valor)
    {
        var p = new StackPanel { Spacing = 1, HorizontalAlignment = HorizontalAlignment.Center };
        var e = UiDron.T(etiqueta, 12, UiDron.Muted, null, false);
        e.HorizontalAlignment = HorizontalAlignment.Center;
        var v = UiDron.T(valor, 13, UiDron.Texto, FontWeight.Bold, false);
        v.HorizontalAlignment = HorizontalAlignment.Center;
        p.Children.Add(e);
        p.Children.Add(v);
        return new Border
        {
            Background = UiDron.C(UiDron.MutedFondo),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            Child = p,
        };
    }

    private Control TarjetaInsumo(Insumo i)
    {
        var bajo = EsBajo(i);
        var categoria = NombreCategoria(i.CategoriaId);
        var (icono, fondo, tinta) = IcoInventario.DeInsumo(i.Nombre, categoria, i.TipoInsumo == "herramienta");

        var cabeza = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 12, Margin = new Thickness(0, 0, 0, 10) };
        cabeza.Children.Add(new Border
        {
            Width = 38,
            Height = 38,
            CornerRadius = new CornerRadius(8),
            Background = UiDron.C(fondo),
            VerticalAlignment = VerticalAlignment.Center,
            Child = UiDron.I(icono, tinta, 18),
        });
        var nombres = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        nombres.Children.Add(UiDron.T(i.Nombre, 15, UiDron.Texto, FontWeight.SemiBold));
        nombres.Children.Add(UiDron.T($"{categoria} · {NombreAlmacen(i.AlmacenId)}", 12, UiDron.Muted));
        Grid.SetColumn(nombres, 1);
        cabeza.Children.Add(nombres);

        var derecha = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Top };
        if (bajo) derecha.Children.Add(UiDron.Badge("Stock bajo", "#FEE2E2", "#B91C1C"));
        if (puedeGestionar && i.Estado != "de_baja") derecha.Children.Add(Acciones(i));
        Grid.SetColumn(derecha, 2);
        cabeza.Children.Add(derecha);

        var cuerpo = new StackPanel();
        cuerpo.Children.Add(cabeza);
        cuerpo.Children.Add(UiDron.Rejilla(3, 8, new[]
        {
            Celdita("Stock actual", $"{UiCultivo.Numero(i.StockDisponible, 2)} {i.UnidadUso}"),
            Celdita("Stock mínimo", $"{UiCultivo.Numero(i.StockMinimo, 2)} {i.UnidadUso}"),
            Celdita("Valor total", UiCultivo.Pesos(i.ValorInventario)),
        }));

        // La vida útil solo aplica a herramientas que traen las horas
        if (i.TipoInsumo == "herramienta" && i.VidaUtilHoras is double vida && vida > 0)
        {
            var usadas = i.HorasUsadas ?? 0;
            var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 8, 0, 4) };
            fila.Children.Add(UiDron.T("Vida útil", 12, UiDron.Muted));
            var horas = UiDron.T($"{UiCultivo.Numero(usadas)}h / {UiCultivo.Numero(vida)}h", 12, UiDron.Muted);
            Grid.SetColumn(horas, 1);
            fila.Children.Add(horas);
            cuerpo.Children.Add(fila);
            cuerpo.Children.Add(UiDron.BarraSimple(Math.Min(100, usadas / vida * 100), "#F16C07"));
        }

        var proveedor = proveedores.FirstOrDefault(p => p.Id == i.ProveedorId)?.Nombre;
        if (!string.IsNullOrWhiteSpace(proveedor))
        {
            var t = UiDron.T($"Proveedor: {proveedor}", 12, UiDron.Muted);
            t.Margin = new Thickness(0, 8, 0, 0);
            cuerpo.Children.Add(t);
        }

        var tarjeta = UiDron.Card(cuerpo, new Thickness(16));
        if (bajo)
        {
            // Velo rojo con borde rojo, como la web
            tarjeta.Background = UiDron.C("#4DFEF2F2");
            tarjeta.BorderBrush = UiDron.C("#FECACA");
        }
        return tarjeta;
    }

    private void PintarAlmacenes()
    {
        var panel = new StackPanel { Spacing = 12 };
        foreach (var a in almacenes)
        {
            var cabeza = UiDron.Fila(12,
                new Border
                {
                    Width = 38,
                    Height = 38,
                    CornerRadius = new CornerRadius(8),
                    Background = UiDron.C("#E0F2FE"),
                    Child = UiDron.I("Warehouse", "#0369A1", 18),
                });
            var nombres = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
            nombres.Children.Add(UiDron.T(a.Nombre, 15, UiDron.Texto, FontWeight.SemiBold));
            if (!string.IsNullOrWhiteSpace(a.Ubicacion)) nombres.Children.Add(UiDron.IconoTexto("MapPin", a.Ubicacion, UiDron.Muted, 12));
            cabeza.Children.Add(nombres);
            cabeza.Margin = new Thickness(0, 0, 0, 12);

            var cuerpo = new StackPanel();
            cuerpo.Children.Add(cabeza);
            cuerpo.Children.Add(UiDron.Rejilla(2, 8, new[]
            {
                Celdita("Items", insumos.Count(i => i.AlmacenId == a.Id).ToString()),
                Celdita("Valor inventario", UiCultivo.Pesos(insumos.Where(i => i.AlmacenId == a.Id).Sum(i => i.ValorInventario))),
            }));
            panel.Children.Add(UiDron.Card(cuerpo, new Thickness(16)));
        }
        if (almacenes.Count == 0) panel.Children.Add(UiDron.T("Aún no hay almacenes registrados.", 14, UiDron.Muted));
        if (puedeGestionar)
        {
            var botones = UiDron.Rejilla(3, 8, new Control[]
            {
                Ancho(UiDron.Btn("Nuevo Almacén", "outline", Ico.Mas, clic: () => _ = NuevoCatalogoAsync("almacen"))),
                Ancho(UiDron.Btn("Nueva Categoría", "outline", Ico.Mas, clic: () => _ = NuevoCatalogoAsync("categoria"))),
                Ancho(UiDron.Btn("Nuevo Proveedor", "outline", Ico.Mas, clic: () => _ = NuevoCatalogoAsync("proveedor"))),
            });
            panel.Children.Add(botones);
        }
        lista.Children.Add(panel);
    }

    private static Button Ancho(Button b)
    {
        b.HorizontalAlignment = HorizontalAlignment.Stretch;
        b.HorizontalContentAlignment = HorizontalAlignment.Center;
        return b;
    }

    private void PintarMovimientos()
    {
        var ordenados = movimientos.OrderByDescending(m => m.Fecha ?? string.Empty).Take(300).ToList();
        if (ordenados.Count == 0)
        {
            lista.Children.Add(UiDron.T("Aún no hay movimientos registrados.", 14, UiDron.Muted));
            return;
        }

        var porId = insumos.ToDictionary(i => i.Id);
        var panel = new StackPanel { Spacing = 12 };
        foreach (var m in ordenados)
        {
            porId.TryGetValue(m.InsumoId, out var insumo);
            var (icono, fondo, tinta, etiqueta) = m.Tipo switch
            {
                "entrada" => ("ArrowUp", "#D1FAE5", "#047857", "Entrada"),
                "salida" => ("ArrowDown", "#FEE2E2", "#B91C1C", "Salida"),
                "ajuste" => ("Minus", "#FFF3E0", "#F16C07", "Ajuste"),
                "traslado" => ("Truck", "#DBEAFE", "#1D4ED8", "Traslado"),
                _ => ("Package", UiDron.MutedFondo, UiDron.Muted, m.Tipo),
            };

            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 12 };
            grid.Children.Add(new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(8),
                Background = UiDron.C(fondo),
                VerticalAlignment = VerticalAlignment.Top,
                Child = UiDron.I(icono, tinta, 16),
            });
            var textos = new StackPanel { Spacing = 1 };
            textos.Children.Add(UiDron.T(insumo?.Nombre ?? $"Ítem #{m.InsumoId}", 14, UiDron.Texto, FontWeight.Medium));
            textos.Children.Add(UiDron.T($"{etiqueta} · {UiCultivo.Fecha(m.Fecha)}", 12, UiDron.Muted));
            if (!string.IsNullOrWhiteSpace(m.Descripcion)) textos.Children.Add(UiDron.T(m.Descripcion, 12, UiDron.Muted));
            Grid.SetColumn(textos, 1);
            grid.Children.Add(textos);

            var signo = m.Tipo == "entrada" ? "+" : m.Tipo == "salida" ? "-" : string.Empty;
            var colorCantidad = m.Tipo == "entrada" ? "#059669" : m.Tipo == "salida" ? "#DC2626" : UiDron.Texto;
            var derecha = new StackPanel { Spacing = 1, HorizontalAlignment = HorizontalAlignment.Right };
            var cant = UiDron.T($"{signo}{UiCultivo.Numero(m.CantidadUso, 2)}", 14, colorCantidad, FontWeight.Bold, false);
            cant.HorizontalAlignment = HorizontalAlignment.Right;
            derecha.Children.Add(cant);
            var quien = UiDron.T(m.Usuario != null ? $"{m.Usuario.Nombre} {m.Usuario.Apellido}".Trim() : "—", 12, UiDron.Muted, null, false);
            quien.HorizontalAlignment = HorizontalAlignment.Right;
            derecha.Children.Add(quien);
            Grid.SetColumn(derecha, 2);
            grid.Children.Add(derecha);

            panel.Children.Add(UiDron.Card(grid, new Thickness(16)));
        }
        lista.Children.Add(panel);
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
