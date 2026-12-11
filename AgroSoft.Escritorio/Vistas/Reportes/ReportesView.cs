using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Reportes;

public static class UiReporte
{
    private static readonly CultureInfo Colombia = new("es-CO");

    private static readonly string[] Paleta =
    {
        "#569058", "#3B82F6", "#F59E0B", "#8B5CF6", "#EF4444", "#14B8A6", "#EC4899", "#84CC16",
    };

    public static string Color(int indice) => Paleta[((indice % Paleta.Length) + Paleta.Length) % Paleta.Length];

    public static string Kg(double valor) => $"{valor.ToString("N0", Colombia)} kg";

    public static string Moneda(double valor) => valor.ToString("C0", Colombia);

    public static string Compacto(double valor)
    {
        var a = Math.Abs(valor);
        if (a >= 1_000_000) return $"{(valor / 1_000_000).ToString("0.#", Colombia)} M";
        if (a >= 1_000) return $"{(valor / 1_000).ToString("0.#", Colombia)} mil";
        return valor.ToString("N0", Colombia);
    }

    public static string Dato(double valor) => valor.ToString("0.#", CultureInfo.InvariantCulture);
}

public class ReportesView : UserControl
{
    private const double AltoGrafica = 200;

    private static readonly CultureInfo Colombia = new("es-CO");

    private readonly StackPanel raiz = new() { Spacing = 0 };

    private ReporteGeneral? reporte;
    private string periodo = "mensual";
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public ReportesView()
    {
        Content = raiz;
        DetachedFromVisualTree += (_, _) => visible = false;
        Pintar();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var pedido = periodo;
        cargando = true;
        error = null;
        Pintar();

        var r = await ReportesService.ObtenerAsync(pedido);
        if (!visible || pedido != periodo) return;

        cargando = false;
        if (r.Ok && r.Dato != null)
        {
            reporte = r.Dato;
            error = null;
        }
        else
        {
            error = string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo cargar el reporte." : r.Mensaje;
        }
        Pintar();
    }

    private string Descripcion() => periodo switch
    {
        "trimestral" => "Últimos 4 trimestres",
        "anual" => "Últimos 5 años",
        _ => "Últimos 6 meses",
    };

    private void Pintar()
    {
        raiz.Children.Clear();

        var cabecera = UiDron.Cabecera("Reportes", "Producción, distribución y finanzas de las unidades productivas", null, Array.Empty<Control>());
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        var etiquetas = new[] { "Mensual", "Trimestral", "Anual" };
        var actual = char.ToUpperInvariant(periodo[0]) + periodo[1..];
        var segmentos = UiCultivo.Segmentos(etiquetas, actual, elegido =>
        {
            var nuevo = elegido.ToLowerInvariant();
            if (nuevo == periodo) return;
            periodo = nuevo;
            _ = CargarAsync();
        });
        segmentos.Margin = new Thickness(0, 0, 0, 8);
        raiz.Children.Add(segmentos);

        var rango = UiDron.T(Descripcion(), 12, UiDron.Muted);
        rango.Margin = new Thickness(0, 0, 0, 20);
        raiz.Children.Add(rango);

        if (error != null)
        {
            var t = UiDron.T(error, 14, "#DC2626");
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }
        if (cargando)
        {
            var t = UiDron.T("Cargando reporte...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        if (reporte == null) return;

        raiz.Children.Add(Resumen(reporte.Resumen ?? new ResumenReporte()));

        if (reporte.Produccion.Count == 0 && reporte.Finanzas.Count == 0)
        {
            raiz.Children.Add(UiCultivo.Vacio(Ico.Info, "Sin datos", "No hay producción ni movimientos financieros en este período."));
            return;
        }

        var fila = UiDron.Rejilla(2, 12, new Control[] { PanelProduccion(reporte), PanelDistribucion(reporte) });
        fila.Margin = new Thickness(0, 0, 0, 12);
        raiz.Children.Add(fila);
        raiz.Children.Add(PanelFinanzas(reporte));
    }

    private static Control Resumen(ResumenReporte r)
    {
        var colorRentabilidad = r.Rentabilidad >= 0 ? "emerald" : "red";
        var grid = UiDron.Rejilla(5, 12, new Control[]
        {
            UiDron.StatCard(Ico.CheckCirculo, "Producción total", UiDron.T(UiReporte.Kg(r.ProduccionTotalKg), 20, UiDron.Texto, FontWeight.Bold)),
            UiDron.StatCard(Ico.CheckCirculo, "Ingresos", UiDron.T(UiReporte.Moneda(r.Ingresos), 20, UiDron.Texto, FontWeight.Bold), null, "emerald"),
            UiDron.StatCard(Ico.Alerta, "Egresos", UiDron.T(UiReporte.Moneda(r.Egresos), 20, UiDron.Texto, FontWeight.Bold), null, "red"),
            UiDron.StatCard(Ico.Info, "Rentabilidad", UiDron.T($"{r.Rentabilidad.ToString("0", Colombia)}%", 20, UiDron.Texto, FontWeight.Bold), null, colorRentabilidad),
            UiDron.StatCard(Ico.Info, "Unidades activas", UiDron.T(r.UnidadesActivas.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "blue"),
        });
        grid.Margin = new Thickness(0, 0, 0, 24);
        return grid;
    }

    private static Border Panel(string titulo, string subtitulo, Control contenido)
    {
        var cuerpo = new StackPanel { Spacing = 0 };
        cuerpo.Children.Add(UiDron.T(titulo, 16, UiDron.Texto, FontWeight.SemiBold));
        var sub = UiDron.T(subtitulo, 12, UiDron.Muted);
        sub.Margin = new Thickness(0, 2, 0, 16);
        cuerpo.Children.Add(sub);
        cuerpo.Children.Add(contenido);

        return new Border
        {
            Background = UiDron.C("#FFFFFF"),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16),
            Child = cuerpo,
        };
    }

    private static Control Leyenda(IEnumerable<(string Nombre, string Color)> items)
    {
        var panel = new WrapPanel { ItemSpacing = 16, LineSpacing = 6, Margin = new Thickness(0, 0, 0, 12) };
        foreach (var (nombre, color) in items)
        {
            var fila = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            fila.Children.Add(new Border
            {
                Width = 10,
                Height = 10,
                CornerRadius = new CornerRadius(5),
                Background = UiDron.C(color),
                VerticalAlignment = VerticalAlignment.Center,
            });
            fila.Children.Add(UiDron.T(nombre, 12, UiDron.Muted));
            panel.Children.Add(fila);
        }
        return panel;
    }

    private static Control PanelProduccion(ReporteGeneral r)
    {
        var etiquetas = r.Produccion.Select(ReportesService.Etiqueta).ToList();
        var grupos = r.Produccion
            .Select(fila => r.Cultivos
                .Select((cultivo, i) => (cultivo, ReportesService.Valor(fila, cultivo), UiReporte.Color(i)))
                .ToList())
            .ToList();

        var contenido = new StackPanel();
        contenido.Children.Add(Leyenda(r.Cultivos.Select((c, i) => (c, UiReporte.Color(i)))));
        contenido.Children.Add(Barras(etiquetas, grupos, true, UiReporte.Kg, v => UiReporte.Compacto(v)));
        return Panel("Producción por cultivo", "Kilogramos cosechados por período", contenido);
    }

    private static Control PanelDistribucion(ReporteGeneral r)
    {
        var total = r.Distribucion.Sum(d => d.Value);
        if (total <= 0)
            return Panel("Distribución por cultivo", "Participación en la producción total", UiDron.T("Sin producción registrada.", 14, UiDron.Muted));

        var colores = r.Distribucion.Select(d =>
        {
            var indice = r.Cultivos.IndexOf(d.Name);
            return UiReporte.Color(indice >= 0 ? indice : r.Distribucion.IndexOf(d));
        }).ToList();

        var contenido = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 24, HorizontalAlignment = HorizontalAlignment.Center };
        contenido.Children.Add(Dona(r.Distribucion, colores, total));

        var detalle = new StackPanel { Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        for (var i = 0; i < r.Distribucion.Count; i++)
        {
            var d = r.Distribucion[i];
            var fila = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            fila.Children.Add(new Border
            {
                Width = 10,
                Height = 10,
                CornerRadius = new CornerRadius(5),
                Background = UiDron.C(colores[i]),
                VerticalAlignment = VerticalAlignment.Center,
            });
            fila.Children.Add(UiDron.T(d.Name, 13, UiDron.Texto, FontWeight.Medium));
            fila.Children.Add(UiDron.T($"{UiReporte.Kg(d.Value)} · {(d.Value / total).ToString("P0", Colombia)}", 12, UiDron.Muted));
            detalle.Children.Add(fila);
        }
        contenido.Children.Add(detalle);

        return Panel("Distribución por cultivo", "Participación en la producción total", contenido);
    }

    private static Control PanelFinanzas(ReporteGeneral r)
    {
        var etiquetas = r.Finanzas.Select(f => f.Periodo).ToList();
        var grupos = r.Finanzas
            .Select(f => new List<(string, double, string)>
            {
                ("Ingresos", f.Ingresos, "#569058"),
                ("Egresos", f.Egresos, "#EF4444"),
            })
            .ToList();

        var contenido = new StackPanel();
        contenido.Children.Add(Leyenda(new[] { ("Ingresos", "#569058"), ("Egresos", "#EF4444") }));
        contenido.Children.Add(Barras(etiquetas, grupos, false, UiReporte.Moneda, v => "$" + UiReporte.Compacto(v)));
        return Panel("Ingresos vs. egresos", "Comparativo financiero por período", contenido);
    }

    private static Control Barras(
        List<string> etiquetas,
        List<List<(string Serie, double Valor, string Color)>> grupos,
        bool apiladas,
        Func<double, string> formatoDetalle,
        Func<double, string> formatoEje)
    {
        var maximo = grupos
            .Select(g => g.Count == 0 ? 0 : apiladas ? g.Sum(s => s.Valor) : g.Max(s => s.Valor))
            .DefaultIfEmpty(0)
            .Max();
        if (maximo <= 0) return UiDron.T("Sin datos en este período.", 14, UiDron.Muted);

        var eje = new Grid { Height = AltoGrafica, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Top };
        var tope = UiDron.T(formatoEje(maximo), 11, UiDron.Muted);
        tope.VerticalAlignment = VerticalAlignment.Top;
        tope.HorizontalAlignment = HorizontalAlignment.Right;
        var base0 = UiDron.T("0", 11, UiDron.Muted);
        base0.VerticalAlignment = VerticalAlignment.Bottom;
        base0.HorizontalAlignment = HorizontalAlignment.Right;
        eje.Children.Add(tope);
        eje.Children.Add(base0);

        var n = Math.Max(1, grupos.Count);
        var columnas = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions(string.Join(",", Enumerable.Repeat("*", n))),
            RowDefinitions = new RowDefinitions("200,Auto"),
        };

        for (var i = 0; i < grupos.Count; i++)
        {
            var area = new Border
            {
                BorderBrush = UiDron.C(UiDron.Borde),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Child = apiladas ? BarraApilada(grupos[i], maximo, formatoDetalle) : BarrasAgrupadas(grupos[i], maximo, formatoDetalle),
            };
            Grid.SetColumn(area, i);
            columnas.Children.Add(area);

            var etiqueta = UiDron.T(i < etiquetas.Count ? etiquetas[i] : string.Empty, 12, UiDron.Muted);
            etiqueta.HorizontalAlignment = HorizontalAlignment.Center;
            etiqueta.Margin = new Thickness(0, 6, 0, 0);
            Grid.SetColumn(etiqueta, i);
            Grid.SetRow(etiqueta, 1);
            columnas.Children.Add(etiqueta);
        }

        var grafica = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        grafica.Children.Add(eje);
        Grid.SetColumn(columnas, 1);
        grafica.Children.Add(columnas);
        return grafica;
    }

    private static Control BarraApilada(List<(string Serie, double Valor, string Color)> serie, double maximo, Func<double, string> formato)
    {
        var pila = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Width = 32 };
        var primero = true;
        foreach (var s in Enumerable.Reverse(serie))
        {
            if (s.Valor <= 0) continue;
            var segmento = new Border
            {
                Width = 32,
                Height = Math.Max(2, s.Valor / maximo * AltoGrafica),
                Background = UiDron.C(s.Color),
                CornerRadius = primero ? new CornerRadius(4, 4, 0, 0) : new CornerRadius(0),
            };
            ToolTip.SetTip(segmento, $"{s.Serie}: {formato(s.Valor)}");
            pila.Children.Add(segmento);
            primero = false;
        }
        return pila;
    }

    private static Control BarrasAgrupadas(List<(string Serie, double Valor, string Color)> serie, double maximo, Func<double, string> formato)
    {
        var fila = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 4,
            VerticalAlignment = VerticalAlignment.Bottom,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        foreach (var s in serie)
        {
            var barra = new Border
            {
                Width = 18,
                Height = s.Valor > 0 ? Math.Max(2, s.Valor / maximo * AltoGrafica) : 0,
                Background = UiDron.C(s.Color),
                CornerRadius = new CornerRadius(4, 4, 0, 0),
                VerticalAlignment = VerticalAlignment.Bottom,
            };
            ToolTip.SetTip(barra, $"{s.Serie}: {formato(s.Valor)}");
            fila.Children.Add(barra);
        }
        return fila;
    }

    private static Control Dona(List<DistribucionReporte> items, List<string> colores, double total)
    {
        const double tam = 180;
        const double radio = tam / 2;
        const double hueco = 108;

        var lienzo = new Canvas { Width = tam, Height = tam };
        var inicio = -Math.PI / 2;

        for (var i = 0; i < items.Count; i++)
        {
            var fraccion = items[i].Value / total;
            if (fraccion <= 0) continue;

            var brocha = UiDron.C(colores[i]);
            var detalle = $"{items[i].Name}: {UiReporte.Kg(items[i].Value)}";

            if (fraccion >= 0.9999)
            {
                var circulo = new Ellipse { Width = tam, Height = tam, Fill = brocha };
                ToolTip.SetTip(circulo, detalle);
                lienzo.Children.Add(circulo);
                break;
            }

            var fin = inicio + fraccion * 2 * Math.PI;
            var x1 = radio + radio * Math.Cos(inicio);
            var y1 = radio + radio * Math.Sin(inicio);
            var x2 = radio + radio * Math.Cos(fin);
            var y2 = radio + radio * Math.Sin(fin);
            var grande = fraccion > 0.5 ? 1 : 0;

            var datos = $"M {UiReporte.Dato(radio)},{UiReporte.Dato(radio)} L {UiReporte.Dato(x1)},{UiReporte.Dato(y1)} " +
                        $"A {UiReporte.Dato(radio)},{UiReporte.Dato(radio)} 0 {grande} 1 {UiReporte.Dato(x2)},{UiReporte.Dato(y2)} Z";

            var porcion = new Path { Data = Geometry.Parse(datos), Fill = brocha };
            ToolTip.SetTip(porcion, detalle);
            lienzo.Children.Add(porcion);
            inicio = fin;
        }

        var centro = new Ellipse { Width = hueco, Height = hueco, Fill = Brushes.White };
        Canvas.SetLeft(centro, (tam - hueco) / 2);
        Canvas.SetTop(centro, (tam - hueco) / 2);
        lienzo.Children.Add(centro);

        return lienzo;
    }
}
