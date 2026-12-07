using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Territorio;

public class PanelDetalleLote : UserControl
{
    private sealed record FinanzaCultivo(int Id, string Nombre, double CostoEstimado, double Egresos, double Ingresos, double ValorEstimado)
    {
        public double Balance => Ingresos - Egresos;
    }

    private readonly bool verFinanzas;
    private readonly StackPanel raiz = new() { Spacing = 0 };

    private int? loteId;
    private string nombreLote = string.Empty;
    private int? subLoteId;
    private string? nombreSublote;
    private string pestana = "Cultivos";
    private bool cargando;
    private string? error;
    private int version;

    private List<Cultivo> cultivosLote = new();
    private List<Cosecha> cosechasTodas = new();
    private List<Venta>? ventas;
    private List<VentaDetalle>? detalles;

    public PanelDetalleLote()
    {
        var usuario = SesionActual.Usuario;
        verFinanzas = usuario != null
            && (usuario.Rol == RolUsuario.Administrador || usuario.Rol == RolUsuario.Instructor || usuario.Puede(PermisosFinanzas.Ver));
        Content = UiTerreno.CardSinRelleno(raiz);
    }

    private string[] Pestanas => verFinanzas ? new[] { "Cultivos", "Cosechas", "Finanzas" } : new[] { "Cultivos", "Cosechas" };

    private List<Cultivo> Cultivos => cultivosLote
        .Where(c => subLoteId == null || c.SubLoteId == subLoteId)
        .ToList();

    private List<Cosecha> Cosechas => cosechasTodas
        .Where(h => h.LoteId == loteId && (subLoteId == null || h.SubLoteId == subLoteId))
        .OrderByDescending(h => h.FechaCosecha ?? string.Empty)
        .ToList();

    public void Mostrar(int lote, string nombre, int? sublote, string? nombreDelSublote)
    {
        var cambioLote = loteId != lote;
        loteId = lote;
        nombreLote = nombre;
        subLoteId = sublote;
        nombreSublote = nombreDelSublote;
        if (cambioLote)
        {
            cultivosLote = new List<Cultivo>();
            _ = CargarAsync(lote);
            return;
        }
        Pintar();
    }

    private async Task CargarAsync(int lote)
    {
        var actual = ++version;
        cargando = true;
        error = null;
        Pintar();

        var tCultivos = CultivosService.ListarPorLoteAsync(lote);
        var tCosechas = CultivosService.CosechasAsync();
        var tVentas = verFinanzas && ventas == null ? VentasService.ListarAsync() : null;
        var tDetalles = verFinanzas && detalles == null ? VentasService.DetallesAsync() : null;

        var rCultivos = await tCultivos;
        var rCosechas = await tCosechas;
        var rVentas = tVentas == null ? null : await tVentas;
        var rDetalles = tDetalles == null ? null : await tDetalles;
        if (actual != version) return;

        cultivosLote = rCultivos.Dato ?? new List<Cultivo>();
        cosechasTodas = rCosechas.Dato ?? new List<Cosecha>();
        if (rVentas is { Ok: true }) ventas = rVentas.Dato ?? new List<Venta>();
        if (rDetalles is { Ok: true }) detalles = rDetalles.Dato ?? new List<VentaDetalle>();

        var fallo = new[] { rCultivos.Ok ? null : rCultivos.Mensaje, rCosechas.Ok ? null : rCosechas.Mensaje, rVentas is { Ok: false } ? rVentas.Mensaje : null, rDetalles is { Ok: false } ? rDetalles.Mensaje : null }
            .FirstOrDefault(m => m != null);
        error = fallo == null ? null : string.IsNullOrWhiteSpace(fallo) ? "No se pudo cargar la información del lote" : fallo;
        cargando = false;
        Pintar();
    }

    private void Pintar()
    {
        raiz.Children.Clear();
        if (loteId == null) return;

        var activa = Pestanas.Contains(pestana) ? pestana : "Cultivos";
        pestana = activa;
        var titulo = nombreSublote != null ? $"{nombreLote} › {nombreSublote}" : nombreLote;

        raiz.Children.Add(UiTerreno.Encabezado(UiDron.Fila(8,
            UiDron.I("Leaf", UiDron.Primario, 13),
            UiDron.T($"Detalle de {titulo}", 13, UiDron.Texto, FontWeight.SemiBold, false))));

        var cuerpo = new StackPanel { Spacing = 12, Margin = new Thickness(16) };
        cuerpo.Children.Add(UiCultivo.Segmentos(Pestanas, activa, t =>
        {
            pestana = t;
            Pintar();
        }));

        if (cargando) cuerpo.Children.Add(UiDron.T("Cargando información...", 14, UiDron.Muted));
        else if (error != null) cuerpo.Children.Add(UiDron.Aviso(error));
        else
        {
            cuerpo.Children.Add(activa switch
            {
                "Cosechas" => TabCosechas(),
                "Finanzas" => TabFinanzas(),
                _ => TabCultivos(),
            });
        }

        raiz.Children.Add(cuerpo);
    }

    private Control TabCultivos()
    {
        var lista = Cultivos;
        if (lista.Count == 0)
        {
            return UiCultivo.Vacio(IcoCultivo.Recorte, "Sin cultivos", "Este lote todavía no tiene cultivos registrados", null, true);
        }
        var filas = lista.Select(c => new Control[]
        {
            UiCultivo.Celda(c.NombreCultivo, UiDron.Texto, FontWeight.Bold),
            UiCultivo.Celda(c.TipoCultivo),
            UiCultivo.Celda(UiCultivo.Fecha(c.FechaSiembra), UiDron.Texto),
            UiCultivo.Celda(UiCultivo.Fecha(c.FechaFinalizacion), UiDron.Texto),
            UiCultivo.Estado(c.Estado),
        }).ToList();
        return UiCultivo.Tabla(new[] { "Cultivo", "Tipo", "Siembra", "Fin", "Estado" }, "*,Auto,Auto,Auto,Auto", filas, null, 12);
    }

    private Control TabCosechas()
    {
        var lista = Cosechas;
        if (lista.Count == 0)
        {
            return UiCultivo.Vacio(IcoCultivo.Escala, "Sin cosechas", "Este lote todavía no tiene cosechas registradas", null, true);
        }

        var totalKg = lista.Sum(h => h.CantidadKg);
        var stockKg = lista.Sum(h => h.StockDisponibleKg);
        var plural = lista.Count != 1 ? "s" : string.Empty;
        var nombres = Cultivos.ToDictionary(c => c.Id, c => c.NombreCultivo);

        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(UiDron.Rejilla(3, 12, new[]
        {
            UiDron.StatCard(IcoCultivo.Escala, "Total cosechado", Valor($"{UiCultivo.Numero(totalKg, 2)} kg"), $"{lista.Count} registro{plural}"),
            UiDron.StatCard(Ico.Hoja, "Stock disponible", Valor($"{UiCultivo.Numero(stockKg, 2)} kg"), null, "emerald"),
            UiDron.StatCard(IcoCultivo.Recorte, "Cultivos con cosecha", Valor(lista.Select(h => h.CultivoId).Distinct().Count().ToString()), null, "blue"),
        }));

        var filas = lista.Select(h => new Control[]
        {
            UiCultivo.Celda(UiCultivo.Fecha(h.FechaCosecha), UiDron.Texto),
            UiCultivo.Celda(nombres.TryGetValue(h.CultivoId, out var n) ? n : $"Cultivo #{h.CultivoId}", UiDron.Texto, FontWeight.Bold),
            UiCultivo.Celda(UiCultivo.Numero(h.CantidadKg, 2), UiDron.Texto, FontWeight.Bold),
            UiCultivo.Calidad(h.Calidad),
            UiCultivo.Celda(string.IsNullOrWhiteSpace(h.Responsable) ? "—" : h.Responsable),
            UiCultivo.Celda(string.IsNullOrWhiteSpace(h.Destino) ? "—" : h.Destino),
        }).ToList();
        panel.Children.Add(UiCultivo.Tabla(
            new[] { "Fecha", "Cultivo", "Cantidad (kg)", "Calidad", "Responsable", "Destino" },
            "Auto,*,Auto,Auto,Auto,Auto", filas, null, 12));
        return panel;
    }

    private List<FinanzaCultivo> Finanzas()
    {
        var pagadas = (ventas ?? new List<Venta>()).Where(v => v.Estado == "pagada").Select(v => v.Id).ToHashSet();
        var detallesVenta = detalles ?? new List<VentaDetalle>();
        var cosechas = Cosechas;
        return Cultivos.Select(c => new FinanzaCultivo(
            c.Id,
            c.NombreCultivo,
            c.CostoEstimado ?? 0,
            c.CostoTotal,
            detallesVenta.Where(d => d.CultivoId == c.Id && pagadas.Contains(d.VentaId)).Sum(d => d.CantidadKg * d.PrecioUnitarioKg),
            cosechas.Where(h => h.CultivoId == c.Id).Sum(h => h.CantidadKg * h.PrecioSugeridoKg))).ToList();
    }

    private Control TabFinanzas()
    {
        var lista = Finanzas();
        if (lista.Count == 0)
        {
            return UiCultivo.Vacio("Wallet", "Sin movimientos", "Este lote no tiene cultivos con movimientos financieros", null, true);
        }

        var ingresos = lista.Sum(f => f.Ingresos);
        var egresos = lista.Sum(f => f.Egresos);
        var estimado = lista.Sum(f => f.ValorEstimado);
        var balance = ingresos - egresos;

        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(UiDron.Rejilla(4, 12, new[]
        {
            UiDron.StatCard("TrendingUp", "Ingresos", Valor(UiCultivo.Pesos(ingresos)), "Ventas pagadas", "emerald"),
            UiDron.StatCard("TrendingDown", "Egresos", Valor(UiCultivo.Pesos(egresos)), "Costo de los cultivos", "red"),
            UiDron.StatCard("Wallet", "Balance", Valor(UiCultivo.Pesos(balance)), null, balance >= 0 ? "primary" : "red"),
            UiDron.StatCard("Coins", "Valor estimado", Valor(UiCultivo.Pesos(estimado)), "Cosechas al precio sugerido", "amber"),
        }));

        var filas = lista.Select(f => new Control[]
        {
            UiCultivo.Celda(f.Nombre, UiDron.Texto, FontWeight.Bold),
            UiCultivo.Celda(f.CostoEstimado > 0 ? UiCultivo.Pesos(f.CostoEstimado) : "—"),
            UiCultivo.Celda(UiCultivo.Pesos(f.Egresos), UiDron.Texto),
            UiCultivo.Celda(UiCultivo.Pesos(f.Ingresos), UiDron.Texto),
            UiCultivo.Celda(UiCultivo.Pesos(f.Balance), f.Balance >= 0 ? "#059669" : "#DC2626", FontWeight.Bold),
        }).ToList();
        var pie = new Control[]
        {
            UiCultivo.Celda("Total", UiDron.Primario, FontWeight.Bold),
            UiCultivo.Celda(string.Empty),
            UiCultivo.Celda(UiCultivo.Pesos(egresos), UiDron.Primario, FontWeight.Bold),
            UiCultivo.Celda(UiCultivo.Pesos(ingresos), UiDron.Primario, FontWeight.Bold),
            UiCultivo.Celda(UiCultivo.Pesos(balance), UiDron.Primario, FontWeight.Bold),
        };
        panel.Children.Add(UiCultivo.Tabla(
            new[] { "Cultivo", "Costo estimado", "Egresos", "Ingresos", "Balance" },
            "*,Auto,Auto,Auto,Auto", filas, pie, 12));
        return panel;
    }

    private static TextBlock Valor(string texto) => UiDron.T(texto, 18, UiDron.Texto, FontWeight.Bold, false);
}
