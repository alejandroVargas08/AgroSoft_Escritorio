using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Cultivos;

public class RegistrarCosechaWindow : VentanaModal
{
    private static readonly (string, object?)[] Unidades =
    {
        ("kg", "kg"), ("Toneladas", "toneladas"), ("Unidades", "unidades"), ("Bultos", "bultos"), ("Cajas", "cajas"),
    };
    private static readonly string[] Calidades = { "Primera", "Segunda", "Tercera", "No clasificada" };
    private static readonly string[] Destinos = { "Venta", "Autoconsumo", "Almacenamiento", "Transformación", "Otro" };

    private readonly Cultivo? fijo;
    private readonly List<Cultivo> activos;
    private readonly ComboBox? cmbCultivo;
    private readonly CalendarDatePicker dtFecha = Fecha(DateTime.Today);
    private readonly TextBox txtCantidad = Texto("0");
    private readonly ComboBox cmbUnidad = Opciones(Unidades, "kg");
    private readonly TextBox txtEquivalente = Texto("Peso total en kg");
    private readonly StackPanel campoEquivalente;
    private readonly ComboBox cmbCalidad = Opciones(Calidades.Select(c => (c, (object?)c)), "Primera");
    private readonly TextBox txtResponsable = Texto("Nombre del responsable");
    private readonly ComboBox cmbDestino = Opciones(Destinos.Select(d => (d, (object?)d)), "Venta");
    private readonly TextBox txtObservaciones = Texto(multilinea: true);
    private readonly ComboBox cmbProducto = Opciones(new[] { ("Seleccionar producto...", (object?)null) });
    private readonly TextBox txtCostoKg = Texto("1800");
    private readonly TextBox txtPrecioKg = Texto("3500");
    private readonly Border resumenCosto;
    private readonly TextBlock lblResumen = UiDron.T(string.Empty, 14, UiDron.Muted);
    private readonly TextBlock lblResumenValor = UiDron.T(string.Empty, 14, UiDron.Texto, FontWeight.Bold, false);
    private readonly Button btnGuardar;
    private List<ProductoAgro> productos = new();
    private bool guardando;

    public RegistrarCosechaWindow() : this(null, new List<Cultivo>())
    {
    }

    public RegistrarCosechaWindow(Cultivo? cultivoFijo, List<Cultivo> cultivos) : base("Registrar cosecha")
    {
        fijo = cultivoFijo;
        activos = cultivos.Where(c => c.Estado == "activo").ToList();

        if (fijo != null)
        {
            Cuerpo.Children.Add(new Border
            {
                Background = UiDron.C("#0D2D7A3E"),
                BorderBrush = UiDron.C("#1A2D7A3E"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10),
                Child = UiDron.Fila(8, UiDron.I(Ico.Hoja, UiDron.Primario, 14), UiDron.T(fijo.NombreCultivo, 14, UiDron.Texto, FontWeight.SemiBold)),
            });
        }
        else
        {
            var opciones = new List<(string, object?)> { ("Seleccionar cultivo...", null) };
            opciones.AddRange(activos.Select(c => (c.NombreCultivo, (object?)c.Id)));
            cmbCultivo = Opciones(opciones);
            cmbCultivo.SelectionChanged += (_, _) =>
            {
                cmbProducto.SelectedIndex = 0;
                ProponerProducto();
                Actualizar();
            };
            Cuerpo.Children.Add(Campo("Cultivo", cmbCultivo));
        }

        Cuerpo.Children.Add(Campo("Fecha de cosecha", dtFecha, true));
        Cuerpo.Children.Add(DosColumnas(Campo("Cantidad", txtCantidad, true), Campo("Unidad", cmbUnidad)));
        campoEquivalente = Campo("Equivale a (kg)", txtEquivalente, true);
        Cuerpo.Children.Add(campoEquivalente);
        Cuerpo.Children.Add(Campo("Calidad", cmbCalidad));
        Cuerpo.Children.Add(Campo("Responsable", txtResponsable));
        Cuerpo.Children.Add(Campo("Destino", cmbDestino));
        Cuerpo.Children.Add(Campo("Observaciones", txtObservaciones));

        var inventario = new StackPanel { Spacing = 12 };
        inventario.Children.Add(UiDron.T("INVENTARIO Y VENTAS", 12, UiDron.Muted, FontWeight.SemiBold));
        inventario.Children.Add(Campo("Producto", cmbProducto));
        inventario.Children.Add(DosColumnas(Campo("Costo por kg", txtCostoKg), Campo("Precio sugerido por kg", txtPrecioKg)));
        var filaResumen = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        filaResumen.Children.Add(lblResumen);
        Grid.SetColumn(lblResumenValor, 1);
        filaResumen.Children.Add(lblResumenValor);
        resumenCosto = new Border
        {
            Background = UiDron.C(UiDron.MutedFondo),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12),
            Child = filaResumen,
        };
        inventario.Children.Add(resumenCosto);
        Cuerpo.Children.Add(new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 8, 0, 0),
            Child = inventario,
        });

        btnGuardar = UiDron.Btn("Registrar cosecha", "primary", clic: () => _ = GuardarAsync());
        Cuerpo.Children.Add(Botones(btnGuardar, UiDron.Btn("Cancelar", "outline", clic: () => Close(false))));

        txtCantidad.TextChanged += (_, _) => Actualizar();
        txtEquivalente.TextChanged += (_, _) => Actualizar();
        txtCostoKg.TextChanged += (_, _) => Actualizar();
        cmbUnidad.SelectionChanged += (_, _) => Actualizar();
        cmbProducto.SelectionChanged += (_, _) => Actualizar();
        dtFecha.SelectedDateChanged += (_, _) => Actualizar();
        Actualizar();
        _ = CargarProductosAsync();
    }

    private Cultivo? CultivoActual => fijo ?? (cmbCultivo != null && Valor(cmbCultivo) is int id ? activos.FirstOrDefault(c => c.Id == id) : null);

    private string UnidadActual => Valor(cmbUnidad) as string ?? "kg";

    private double Cantidad => Numero(txtCantidad.Text) ?? 0;

    private double Kg => UnidadActual switch
    {
        "kg" => Cantidad,
        "toneladas" => Cantidad * 1000,
        _ => Numero(txtEquivalente.Text) ?? 0,
    };

    private double CostoKg => Numero(txtCostoKg.Text) ?? 0;

    private bool Completo => CultivoActual != null && dtFecha.SelectedDate != null && Cantidad > 0 && Kg > 0 && Valor(cmbProducto) is int;

    private async Task CargarProductosAsync()
    {
        var r = await CultivosService.ProductosAsync();
        productos = r.Dato ?? new List<ProductoAgro>();
        foreach (var p in productos) cmbProducto.Items.Add(new ComboBoxItem { Content = p.Nombre, Tag = p.Id });
        ProponerProducto();
        Actualizar();
    }

    private void ProponerProducto()
    {
        var cultivo = CultivoActual;
        if (cultivo == null || Valor(cmbProducto) is int || productos.Count == 0) return;
        var tipo = cultivo.TipoCultivo.ToLowerInvariant();
        var parecido = productos.FirstOrDefault(p => p.Nombre.ToLowerInvariant().Contains(tipo) || tipo.Contains(p.Nombre.ToLowerInvariant()));
        if (parecido == null) return;
        cmbProducto.SelectedIndex = productos.IndexOf(parecido) + 1;
    }

    private void Actualizar()
    {
        campoEquivalente.IsVisible = UnidadActual is not ("kg" or "toneladas");
        var kg = Kg;
        var costo = CostoKg;
        resumenCosto.IsVisible = kg > 0 && costo > 0;
        lblResumen.Text = $"Costo de la cosecha ({UiCultivo.Numero(kg, 2)} kg)";
        lblResumenValor.Text = UiCultivo.Pesos(kg * costo);
        btnGuardar.IsEnabled = Completo && !guardando;
    }

    private async Task GuardarAsync()
    {
        var cultivo = CultivoActual;
        if (!Completo || cultivo == null || Valor(cmbProducto) is not int productoId) return;
        MostrarError(null);
        guardando = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Guardando...");

        var calidad = (Valor(cmbCalidad) as string) switch
        {
            "Segunda" => "B",
            "Tercera" or "No clasificada" => "C",
            _ => "A",
        };
        var kg = Kg;
        var costoKg = CostoKg;
        var responsable = txtResponsable.Text?.Trim();
        var observaciones = txtObservaciones.Text?.Trim();
        var datos = new
        {
            productoAgroId = productoId,
            cultivoId = cultivo.Id,
            loteId = cultivo.LoteId,
            subLoteId = cultivo.SubLoteId is int s && s > 0 ? s : (int?)null,
            calidad,
            fechaCosecha = dtFecha.SelectedDate!.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            cantidad = Cantidad,
            unidad = UnidadActual,
            cantidadKg = kg,
            stockDisponibleKg = kg,
            costoUnitarioKg = costoKg,
            costoTotal = Math.Round(kg * costoKg),
            precioSugeridoKg = Numero(txtPrecioKg.Text) ?? 0,
            destino = Valor(cmbDestino) as string,
            responsable = string.IsNullOrEmpty(responsable) ? null : responsable,
            observaciones = string.IsNullOrEmpty(observaciones) ? null : observaciones,
        };
        var r = await CultivosService.RegistrarCosechaAsync(datos);
        guardando = false;
        TextoBoton(btnGuardar, "Registrar cosecha");
        if (r.Ok)
        {
            Close(true);
            return;
        }
        MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo registrar la cosecha." : r.Mensaje);
        Actualizar();
    }
}
