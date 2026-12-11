using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Inventario;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Actividades;

/// <summary>
/// Apartar insumos para una actividad, como el modal "Insumos" de la web.
/// Abierta desde una tarjeta ya sabe la actividad; desde el encabezado la pregunta.
/// El tope de cada contador es lo disponible (ya descuenta lo reservado por otras).
/// </summary>
public class InsumosActividadWindow : VentanaModal
{
    private readonly Actividad? actividad;
    private readonly List<Actividad> actividades;
    private readonly TextBox txtBusqueda = new() { PlaceholderText = "Buscar insumo por nombre..." };
    private readonly StackPanel lista = new() { Spacing = 8 };
    private readonly TextBlock lblSeleccion = UiDron.T("Ningún insumo seleccionado", 14, UiDron.Texto, FontWeight.SemiBold);
    private readonly TextBlock lblAyuda = UiDron.T("Agrega al menos un insumo para confirmar", 12, UiDron.Muted);
    private readonly Button btnConfirmar;
    private readonly ComboBox? cmbActividad;

    private List<Insumo> insumos = new();
    private Dictionary<int, string> categorias = new();
    private HashSet<int> yaReservados = new();
    private readonly Dictionary<int, int> cantidades = new();
    private bool cargando = true;
    private bool guardando;
    private string? errorCarga;

    public InsumosActividadWindow(Actividad? actividad, List<Actividad> actividades) : base("Insumos")
    {
        this.actividad = actividad;
        this.actividades = actividades;
        Width = 672;

        // Buscador gris redondeado con lupa, como la web
        txtBusqueda.BorderThickness = new Thickness(0);
        txtBusqueda.Background = Brushes.Transparent;
        txtBusqueda.Padding = new Thickness(0, 4);
        txtBusqueda.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty) PintarLista();
        };
        var buscador = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 8 };
        buscador.Children.Add(UiDron.I(Ico.Buscar, UiDron.Muted, 14));
        Grid.SetColumn(txtBusqueda, 1);
        buscador.Children.Add(txtBusqueda);
        Cuerpo.Children.Add(new Border
        {
            Background = UiDron.C(UiDron.MutedFondo),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12, 4),
            Child = buscador,
        });

        Cuerpo.Children.Add(lista);

        if (actividad == null)
        {
            cmbActividad = Opciones(new[] { ("Seleccione una actividad", (object?)null) }
                .Concat(actividades.Select(a => (string.IsNullOrWhiteSpace(a.Subtipo) ? a.Tipo : $"{a.Tipo} — {a.Subtipo}", (object?)a.Id))));
            cmbActividad.SelectionChanged += (_, _) => ActualizarPie();
            Cuerpo.Children.Add(Campo("¿Para cuál actividad?", cmbActividad));
        }

        btnConfirmar = UiDron.Btn("Confirmar", "primary", null, false, () => _ = ConfirmarAsync());
        var textos = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        textos.Children.Add(lblSeleccion);
        textos.Children.Add(lblAyuda);
        var pie = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 16 };
        pie.Children.Add(textos);
        Grid.SetColumn(btnConfirmar, 1);
        btnConfirmar.VerticalAlignment = VerticalAlignment.Center;
        pie.Children.Add(btnConfirmar);
        Cuerpo.Children.Add(new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 12, 0, 0),
            Child = pie,
        });

        ActualizarPie();
        PintarLista();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var tInsumos = InventarioService.InsumosAsync();
        var tCategorias = InventarioService.CategoriasAsync();
        var tReservas = actividad == null ? null : ActividadesService.ReservasAsync(actividad.Id);

        var rInsumos = await tInsumos;
        var rCategorias = await tCategorias;
        insumos = rInsumos.Dato ?? new List<Insumo>();
        categorias = (rCategorias.Dato ?? new List<CategoriaInsumo>()).ToDictionary(c => c.Id, c => c.Nombre);
        if (tReservas != null) yaReservados = ((await tReservas).Dato ?? new List<ReservaInsumo>()).Select(r => r.InsumoId).ToHashSet();
        errorCarga = rInsumos.Ok ? null : "No se pudo cargar el inventario.";
        cargando = false;
        PintarLista();
    }

    private string Categoria(int id) => categorias.TryGetValue(id, out var n) ? n : "Sin categoría";

    private void PintarLista()
    {
        lista.Children.Clear();
        if (cargando)
        {
            lista.Children.Add(UiDron.T("Cargando insumos…", 14, UiDron.Muted));
            return;
        }
        if (errorCarga != null)
        {
            lista.Children.Add(UiDron.T(errorCarga, 14, "#DC2626"));
            return;
        }

        var termino = UiActividad.Normalizar(txtBusqueda.Text);
        var visibles = insumos
            .Where(i => i.TipoInsumo != "herramienta" && !yaReservados.Contains(i.Id))
            .Where(i => termino.Length == 0 || UiActividad.Normalizar(i.Nombre).Contains(termino))
            .ToList();

        if (visibles.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio("Package", "Sin resultados", termino.Length > 0
                ? $"No hay insumos con \"{txtBusqueda.Text}\""
                : "Todos los insumos del inventario ya están reservados en esta actividad"));
            return;
        }

        foreach (var i in visibles) lista.Children.Add(Fila(i));
    }

    private Control Fila(Insumo insumo)
    {
        var cantidad = cantidades.TryGetValue(insumo.Id, out var c) ? c : 0;
        var elegido = cantidad > 0;
        var sinStock = insumo.StockDisponible <= 0;
        var stockBajo = !sinStock && insumo.StockDisponible < insumo.StockMinimo;
        var categoria = Categoria(insumo.CategoriaId);
        var (icono, fondo, tinta) = IcoInventario.DeInsumo(insumo.Nombre, categoria, false);

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 12 };
        grid.Children.Add(new Border
        {
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(8),
            Background = UiDron.C(fondo),
            VerticalAlignment = VerticalAlignment.Center,
            Child = UiDron.I(icono, tinta, 16),
        });

        var nombre = new WrapPanel { ItemSpacing = 6, LineSpacing = 2 };
        nombre.Children.Add(UiDron.T(insumo.Nombre, 14, UiDron.Texto, FontWeight.SemiBold, false));
        if (sinStock) nombre.Children.Add(Chip("Sin stock"));
        if (stockBajo) nombre.Children.Add(Chip("Stock bajo"));
        var textos = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        textos.Children.Add(nombre);
        textos.Children.Add(UiDron.T($"{UiCultivo.Numero(insumo.StockDisponible)} {insumo.UnidadUso} disponibles · {categoria}", 12, UiDron.Muted));
        Grid.SetColumn(textos, 1);
        grid.Children.Add(textos);

        Control accion;
        if (elegido)
        {
            var menos = Paso("−", false, () => Ajustar(insumo, -1));
            var mas = Paso("+", true, () => Ajustar(insumo, 1));
            mas.IsEnabled = cantidad < insumo.StockDisponible;
            var numero = UiDron.T(cantidad.ToString(), 14, UiDron.Primario, FontWeight.Bold, false);
            numero.Width = 32;
            numero.TextAlignment = TextAlignment.Center;
            numero.VerticalAlignment = VerticalAlignment.Center;
            accion = UiDron.Fila(4, menos, numero, mas);
        }
        else
        {
            var agregar = UiDron.Btn("Agregar", "primary", null, true, () => Ajustar(insumo, 1));
            agregar.IsEnabled = !sinStock;
            accion = agregar;
        }
        accion.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(accion, 2);
        grid.Children.Add(accion);

        return new Border
        {
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(2),
            BorderBrush = UiDron.C(elegido ? UiDron.Primario : UiDron.Borde),
            Background = UiDron.C(elegido ? "#0D2D7A3E" : "#FFFFFF"),
            Padding = new Thickness(12),
            Opacity = sinStock ? 0.5 : 1,
            Child = grid,
        };
    }

    private static Border Chip(string texto) => new()
    {
        Background = UiDron.C("#FEE2E2"),
        CornerRadius = new CornerRadius(999),
        Padding = new Thickness(6, 1),
        VerticalAlignment = VerticalAlignment.Center,
        Child = UiDron.T(texto, 10, "#B91C1C", FontWeight.Bold, false),
    };

    private static Button Paso(string texto, bool principal, Action clic)
    {
        var boton = new Button
        {
            Content = texto,
            Width = 28,
            Height = 28,
            Padding = new Thickness(0),
            CornerRadius = new CornerRadius(8),
            FontSize = 15,
            FontWeight = FontWeight.Bold,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Background = principal ? UiDron.C("#2D7A3E") : UiDron.C(UiDron.MutedFondo),
            Foreground = principal ? Brushes.White : UiDron.Tc(UiDron.Texto),
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
        };
        boton.Click += (_, _) => clic();
        return boton;
    }

    private void Ajustar(Insumo insumo, int delta)
    {
        var actual = cantidades.TryGetValue(insumo.Id, out var c) ? c : 0;
        cantidades[insumo.Id] = (int)Math.Max(0, Math.Min(Math.Floor(insumo.StockDisponible), actual + delta));
        PintarLista();
        ActualizarPie();
    }

    private int? Destino() => actividad?.Id ?? (cmbActividad == null ? null : Valor(cmbActividad) as int?);

    private void ActualizarPie()
    {
        var n = cantidades.Values.Count(v => v > 0);
        var s = n == 1 ? string.Empty : "s";
        lblSeleccion.Text = n > 0 ? $"{n} insumo{s} seleccionado{s}" : "Ningún insumo seleccionado";
        lblAyuda.Text = n == 0 ? "Agrega al menos un insumo para confirmar"
            : Destino() == null ? "Elige la actividad a la que se apartan"
            : "Se reservarán para esta actividad";
        btnConfirmar.IsEnabled = n > 0 && Destino() != null && !guardando;
    }

    private async Task ConfirmarAsync()
    {
        if (Destino() is not int destino) return;
        guardando = true;
        TextoBoton(btnConfirmar, "Reservando…");
        ActualizarPie();
        MostrarError(null);

        // El backend reserva un insumo por llamada, así que van en serie
        foreach (var (insumoId, cantidad) in cantidades.Where(p => p.Value > 0).ToList())
        {
            var r = await ActividadesService.ReservarAsync(destino, insumoId, cantidad);
            if (!r.Ok)
            {
                guardando = false;
                TextoBoton(btnConfirmar, "Confirmar");
                ActualizarPie();
                MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron apartar los insumos." : r.Mensaje);
                return;
            }
            cantidades.Remove(insumoId);
        }
        Close(true);
    }
}
