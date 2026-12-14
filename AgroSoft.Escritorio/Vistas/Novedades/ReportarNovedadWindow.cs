using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Novedades;

public class ReportarNovedadWindow : VentanaModal
{
    // Igual a la web: el tipo se elige en tarjetas y la urgencia en tres botones de color
    private static readonly (string Valor, string Descripcion)[] Descripciones =
    {
        ("insumo_bajo", "Producto próximo a agotarse"),
        ("herramienta_danada", "Equipo dañado o perdido"),
        ("problema_cultivo", "Enfermedad, plaga u otro"),
        ("otro", "Cualquier otra novedad"),
    };
    private static readonly (string Valor, string Texto, string Fondo, string Tinta)[] Urgencias =
    {
        ("low", "Baja", "#FFFAD1", "#E6B800"),
        ("medium", "Media", "#FFF3E0", "#F16C07"),
        ("high", "Alta", "#FEE2E2", "#DC2626"),
    };
    private string? tipo;
    private string urgencia = "medium";
    private readonly Grid tarjetasTipo = new() { ColumnDefinitions = new ColumnDefinitions("*,10,*"), RowDefinitions = new RowDefinitions("Auto,10,Auto") };
    private readonly Grid botonesUrgencia = new() { ColumnDefinitions = new ColumnDefinitions("*,10,*,10,*") };
    private readonly ComboBox cmbInsumo;
    private readonly ComboBox cmbActividad;
    private readonly TextBox txtHerramienta = Texto("Ej: Machete, bomba de espalda...");
    private readonly TextBox txtDescripcion = Texto("Cuéntale a tu instructor qué pasó (mínimo 10 caracteres)...", multilinea: true);
    private readonly StackPanel campoInsumo;
    private readonly StackPanel campoHerramienta;
    private readonly Button btnGuardar;
    private bool guardando;

    public ReportarNovedadWindow(List<InsumoOpcion> insumos, List<ActividadResumen> actividades) : base("Reportar novedad")
    {
        var opcionesInsumo = new List<(string, object?)> { ("Selecciona un insumo", null) };
        opcionesInsumo.AddRange(insumos.OrderBy(i => i.Nombre).Select(i => (i.Nombre, (object?)i.Id)));
        cmbInsumo = Opciones(opcionesInsumo);

        var opcionesActividad = new List<(string, object?)> { ("Ninguna", null) };
        opcionesActividad.AddRange(actividades.OrderBy(a => a.Nombre).Select(a => (a.Nombre, (object?)a.Id)));
        cmbActividad = Opciones(opcionesActividad);

        campoInsumo = Campo("Insumo que se está acabando", cmbInsumo, true);
        campoHerramienta = Campo("Herramienta dañada", txtHerramienta, true);

        Width = 620;
        Cuerpo.Spacing = 18;
        txtDescripcion.Watermark = "Describe la novedad con el mayor detalle posible...";
        txtDescripcion.MinHeight = 96;

        Cuerpo.Children.Add(Seccion("Tipo de novedad", tarjetasTipo));
        Cuerpo.Children.Add(campoInsumo);
        Cuerpo.Children.Add(campoHerramienta);
        Cuerpo.Children.Add(Seccion("Descripción", txtDescripcion));
        Cuerpo.Children.Add(Seccion("Urgencia", botonesUrgencia));
        Cuerpo.Children.Add(Seccion("Tarea relacionada (opcional)", cmbActividad));

        btnGuardar = UiDron.Btn("Enviar novedad", "primary", clic: () => _ = GuardarAsync());
        btnGuardar.HorizontalAlignment = HorizontalAlignment.Stretch;
        btnGuardar.Padding = new Thickness(16, 12);
        Cuerpo.Children.Add(btnGuardar);

        txtDescripcion.TextChanged += (_, _) => ActualizarBoton();
        PintarTipos();
        PintarUrgencias();
        ActualizarCampos();
    }

    private static Control Seccion(string titulo, Control control)
    {
        var panel = new StackPanel { Spacing = 8 };
        panel.Children.Add(UiDron.T(titulo, 15, UiDron.Texto, FontWeight.SemiBold));
        panel.Children.Add(control);
        return panel;
    }

    private void PintarTipos()
    {
        tarjetasTipo.Children.Clear();
        for (var i = 0; i < Descripciones.Length; i++)
        {
            var (valor, descripcion) = Descripciones[i];
            var (etiqueta, icono, fondo, tinta) = UiNovedad.MetaTipo(valor);
            var elegido = tipo == valor;
            var contenido = new StackPanel { Spacing = 4, HorizontalAlignment = HorizontalAlignment.Center };
            contenido.Children.Add(new Border
            {
                Background = UiDron.C(fondo),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 6),
                Child = UiDron.I(icono, tinta, 20),
            });
            var t = UiDron.T(etiqueta, 14, UiDron.Texto, FontWeight.SemiBold);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            contenido.Children.Add(t);
            var d = UiDron.T(descripcion, 12, UiDron.Muted);
            d.HorizontalAlignment = HorizontalAlignment.Center;
            contenido.Children.Add(d);
            var tarjeta = new Border
            {
                Background = UiDron.C(elegido ? "#ECFDF5" : "#FFFFFF"),
                BorderBrush = UiDron.C(elegido ? "#2D7A3E" : UiDron.Borde),
                BorderThickness = new Thickness(elegido ? 2 : 1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(12, 16),
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                Child = contenido,
            };
            var v = valor;
            tarjeta.PointerReleased += (_, _) =>
            {
                tipo = v;
                PintarTipos();
                ActualizarCampos();
            };
            Grid.SetColumn(tarjeta, (i % 2) * 2);
            Grid.SetRow(tarjeta, (i / 2) * 2);
            tarjetasTipo.Children.Add(tarjeta);
        }
    }

    private void PintarUrgencias()
    {
        botonesUrgencia.Children.Clear();
        for (var i = 0; i < Urgencias.Length; i++)
        {
            var (valor, texto, fondo, tinta) = Urgencias[i];
            var elegida = urgencia == valor;
            var t = UiDron.T(texto, 14, elegida ? tinta : UiDron.Texto, FontWeight.SemiBold);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            var boton = new Border
            {
                Background = UiDron.C(elegida ? fondo : "#FFFFFF"),
                BorderBrush = UiDron.C(elegida ? tinta : UiDron.Borde),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(0, 10),
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                Child = t,
            };
            var v = valor;
            boton.PointerReleased += (_, _) =>
            {
                urgencia = v;
                PintarUrgencias();
            };
            Grid.SetColumn(boton, i * 2);
            botonesUrgencia.Children.Add(boton);
        }
    }

    private void ActualizarBoton() =>
        btnGuardar.IsEnabled = !guardando && tipo != null && (txtDescripcion.Text?.Trim().Length ?? 0) > 0;

    private void ActualizarCampos()
    {
        campoInsumo.IsVisible = tipo == "insumo_bajo";
        campoHerramienta.IsVisible = tipo == "herramienta_danada";
        ActualizarBoton();
    }

    private async Task GuardarAsync()
    {
        if (guardando) return;
        MostrarError(null);

        if (tipo == null) { MostrarError("Elige el tipo de novedad."); return; }
        var insumoId = Valor(cmbInsumo) as int?;
        var herramienta = txtHerramienta.Text?.Trim() ?? string.Empty;
        var descripcion = txtDescripcion.Text?.Trim() ?? string.Empty;

        if (tipo == "insumo_bajo" && insumoId == null) { MostrarError("Selecciona el insumo que se está acabando."); return; }
        if (tipo == "herramienta_danada" && herramienta.Length == 0) { MostrarError("Indica cuál es la herramienta."); return; }
        if (descripcion.Length < 10) { MostrarError("La descripción debe tener al menos 10 caracteres."); return; }
        if (descripcion.Length > 1000) { MostrarError("La descripción no puede superar los 1000 caracteres."); return; }

        guardando = true;
        btnGuardar.IsEnabled = false;
        TextoBoton(btnGuardar, "Enviando...");

        var r = await NovedadesService.ReportarAsync(new
        {
            tipo,
            urgencia,
            descripcion,
            actividadId = Valor(cmbActividad) as int?,
            insumoId = tipo == "insumo_bajo" ? insumoId : null,
            nombreHerramienta = tipo == "herramienta_danada" ? herramienta : null,
        });

        guardando = false;
        btnGuardar.IsEnabled = true;
        TextoBoton(btnGuardar, "Enviar novedad");
        if (r.Ok) Close(true);
        else MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo enviar la novedad." : r.Mensaje);
    }
}
