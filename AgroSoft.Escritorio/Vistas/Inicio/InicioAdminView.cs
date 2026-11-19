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

namespace AgroSoft.Escritorio.Vistas.Inicio;

public class InicioAdminView : UserControl
{
    private static readonly string[] Meses = { "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic" };

    private readonly Action<string> abrir;
    private readonly StackPanel raiz = new() { Spacing = 16 };
    private List<UsuarioResumen>? usuarios;
    private List<ProgramaResumen>? programas;
    private ReporteGeneral? reporte;
    private List<IncidenciaResumen>? incidencias;
    private List<SensorDto>? sensores;
    private List<ElementoConId>? bajoStock;
    private string? error;
    private bool cargando = true;

    public InicioAdminView(Action<string> abrir)
    {
        this.abrir = abrir;
        Content = raiz;
        Pintar();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var tUsuarios = InicioService.UsuariosAsync();
        var tProgramas = InicioService.ProgramasResumenAsync();
        var tReporte = InicioService.ReporteMensualAsync();
        var tIncidencias = InicioService.IncidenciasAsync();
        var tSensores = InicioService.SensoresAsync();
        var tStock = InicioService.InsumosBajoStockAsync();

        var rUsuarios = await tUsuarios;
        usuarios = rUsuarios.Ok ? rUsuarios.Dato ?? new List<UsuarioResumen>() : null;
        error = rUsuarios.Ok ? null : string.IsNullOrWhiteSpace(rUsuarios.Mensaje) ? "No se pudieron cargar los indicadores." : rUsuarios.Mensaje;
        var rProgramas = await tProgramas;
        programas = rProgramas.Ok ? rProgramas.Dato ?? new List<ProgramaResumen>() : null;
        var rReporte = await tReporte;
        reporte = rReporte.Ok ? rReporte.Dato ?? new ReporteGeneral() : null;
        var rIncidencias = await tIncidencias;
        incidencias = rIncidencias.Ok ? rIncidencias.Dato ?? new List<IncidenciaResumen>() : null;
        var rSensores = await tSensores;
        sensores = rSensores.Ok ? rSensores.Dato ?? new List<SensorDto>() : null;
        var rStock = await tStock;
        bajoStock = rStock.Ok ? rStock.Dato ?? new List<ElementoConId>() : null;
        cargando = false;
        Pintar();
    }

    private static bool DelMesActual(string fecha)
    {
        if (!DateTime.TryParse(fecha, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var f)) return false;
        var local = f.ToLocalTime();
        return local.Year == DateTime.Now.Year && local.Month == DateTime.Now.Month;
    }

    private void Pintar()
    {
        raiz.Children.Clear();
        var titulo = new StackPanel { Spacing = 4, Margin = new Thickness(0, 0, 0, 8) };
        titulo.Children.Add(UiDron.T("Dashboard Administración", 24, UiDron.Texto, FontWeight.Bold));
        titulo.Children.Add(UiDron.T("Vista general del sistema AgroSoft", 14, UiDron.Muted));
        raiz.Children.Add(titulo);

        if (error != null) raiz.Children.Add(UiDron.Aviso(error));

        var finanzas = reporte?.Finanzas ?? new List<FilaFinanzas>();
        var mesActual = finanzas.FirstOrDefault(f => f.Periodo == Meses[DateTime.Now.Month - 1]);
        var nuevos = usuarios?.Count(u => DelMesActual(u.CreadoEn)) ?? 0;
        var pendientes = usuarios?.Count(u => u.Estado == "pendiente") ?? 0;

        raiz.Children.Add(UiDron.Rejilla(5, 12, new[]
        {
            UiInicio.Stat(IcoInicio.Usuarios, "Usuarios", usuarios == null ? "—" : usuarios.Count.ToString(), "primary",
                usuarios == null ? null : $"{nuevos} {(nuevos == 1 ? "nuevo" : "nuevos")} este mes"),
            UiInicio.Stat(Ico.Brote, "Unidades Activas", reporte == null ? "—" : (reporte.Resumen?.UnidadesActivas ?? 0).ToString(), "emerald"),
            UiInicio.Stat(IcoInicio.Dinero, "Ingresos", reporte == null ? "—" : UiInicio.Pesos(mesActual?.Ingresos ?? 0), "amber", "este mes"),
            UiInicio.Stat(Ico.Alerta, "Alertas Activas", incidencias == null ? "—" : incidencias.Count(i => i.Estado != "resolved").ToString(), "red"),
            UiInicio.Stat(IcoInicio.UsuarioCheck, "Solicitudes pendientes", pendientes.ToString(), pendientes > 0 ? "amber" : "emerald",
                clic: () => abrir("solicitudes")),
        }));

        var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("*,16,*") };
        fila.Children.Add(TarjetaFinanzas(finanzas));
        var accesos = TarjetaAccesos();
        Grid.SetColumn(accesos, 2);
        fila.Children.Add(accesos);
        raiz.Children.Add(fila);

        var conectados = sensores?.Count(s => s.EnLinea) ?? 0;
        var activas = programas?.Where(p => p.Estado == "activo").ToList() ?? new List<ProgramaResumen>();
        raiz.Children.Add(UiDron.Rejilla(3, 12, new[]
        {
            Mini("Sensores", sensores == null ? "—" : $"{conectados}/{sensores.Count}", UiDron.Primario,
                UiDron.T("En línea", 12, UiDron.Muted),
                sensores == null ? null : UiDron.T($"{sensores.Count - conectados} desconectados", 12, "#EF4444")),
            Mini("Programas Activos", programas == null ? "—" : activas.Count.ToString(), UiDron.Primario,
                UiDron.T("Fichas activas", 12, UiDron.Muted),
                programas == null ? null : UiDron.T($"{activas.Sum(p => p.TotalAprendices)} aprendices", 12, UiDron.Muted)),
            Mini("Inventario crítico", bajoStock == null ? "—" : bajoStock.Count.ToString(), "#EF4444",
                UiDron.T("Items bajo mínimo", 12, UiDron.Muted),
                VerInventario()),
        }));
    }

    private Control TarjetaFinanzas(List<FilaFinanzas> finanzas)
    {
        var panel = new StackPanel();
        panel.Children.Add(UiInicio.TituloTarjeta("Ingresos vs Egresos"));
        if (cargando || finanzas.Count == 0)
        {
            var vacio = UiDron.T(cargando ? "Cargando..." : "Sin movimientos financieros registrados.", 14, UiDron.Muted);
            vacio.HorizontalAlignment = HorizontalAlignment.Center;
            panel.Children.Add(new Grid { Height = 200, Children = { vacio } });
            return UiDron.Card(panel);
        }
        panel.Children.Add(new Grafica(
            finanzas.Select(f => f.Periodo).ToList(),
            new[]
            {
                new SerieGrafica("Ingresos", UiDron.Primario, finanzas.Select(f => f.Ingresos).ToList()),
                new SerieGrafica("Egresos", "#DC2626", finanzas.Select(f => f.Egresos).ToList()),
            },
            true, 200,
            v => (v / 1000000).ToString("0.0", CultureInfo.InvariantCulture) + "M",
            UiInicio.Pesos));
        return UiDron.Card(panel);
    }

    private Control TarjetaAccesos()
    {
        var panel = new StackPanel();
        panel.Children.Add(UiInicio.TituloTarjeta("Accesos rápidos Admin"));
        panel.Children.Add(UiDron.Rejilla(2, 8, new Control[]
        {
            UiInicio.Acceso(IcoInicio.Usuarios, "Gestión Usuarios", () => abrir("usuarios"), false),
            UiInicio.Acceso(IcoInicio.Escudo, "Roles y Permisos", () => abrir("roles"), false),
            UiInicio.Acceso(IcoInicio.Birrete, "Programas SENA", () => abrir("programas"), false),
            UiInicio.Acceso(IcoInicio.Ajustes, "Config. Sistema", () => abrir("config-sistema"), false),
        }));
        return UiDron.Card(panel);
    }

    private Control VerInventario()
    {
        var texto = UiDron.T("Ver inventario", 12, UiDron.Primario);
        texto.PointerEntered += (_, _) => texto.TextDecorations = TextDecorations.Underline;
        texto.PointerExited += (_, _) => texto.TextDecorations = null;
        return UiInicio.Clic(texto, () => abrir("inventario"));
    }

    private static Control Mini(string titulo, string valor, string color, Control linea1, Control? linea2)
    {
        var panel = new StackPanel();
        var t = UiDron.T(titulo, 14, UiDron.Texto, FontWeight.SemiBold);
        t.Margin = new Thickness(0, 0, 0, 8);
        panel.Children.Add(t);
        var detalle = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        detalle.Children.Add(linea1);
        if (linea2 != null) detalle.Children.Add(linea2);
        panel.Children.Add(UiDron.Fila(12, UiDron.T(valor, 24, color, FontWeight.Bold, false), detalle));
        return UiDron.Card(panel);
    }
}
