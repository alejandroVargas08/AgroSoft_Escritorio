using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.Conexiones;

/// <summary>
/// RF30 — Anomalías: historial de lecturas fuera de rango de los sensores,
/// con filtros por periodo, estado y sensor, exportación a CSV y la opción de
/// descartar las que siguen activas.
/// </summary>
public class AnomaliasView : UserControl
{
    private static readonly CultureInfo Colombia = new("es-CO");

    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel datos = new();
    private readonly TextBlock lblError = UiDron.T(string.Empty, 14, "#DC2626");
    private readonly ComboBox cmbEstado;
    private readonly ComboBox cmbSensor = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ContentControl periodos = new() { Width = 380 };
    private readonly DispatcherTimer reloj = new() { Interval = TimeSpan.FromSeconds(30) };
    private readonly bool puedeGestionar;

    private List<Anomalia> anomalias = new();
    private Dictionary<int, SensorDto> sensores = new();
    private Dictionary<int, string> lotes = new();
    private string periodo = "30 días";
    private bool cargando = true;
    private bool visible = true;

    public AnomaliasView()
    {
        Content = raiz;
        puedeGestionar = SesionActual.Usuario?.Puede(PermisosSensores.Gestionar) == true;

        var exportar = UiDron.Btn("Exportar CSV", "ghost", Ico.Archivo, true, () => _ = ExportarAsync());
        var cabecera = UiDron.Cabecera("Anomalías", "Lecturas de sensores fuera del rango operativo", null, exportar);
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        lblError.IsVisible = false;
        lblError.Margin = new Thickness(0, 0, 0, 16);
        raiz.Children.Add(lblError);

        cmbEstado = VentanaModal.Opciones(new (string, object?)[]
        {
            ("Todos los estados", null), ("Activas", "activa"), ("Normalizadas", "normalizada"), ("Descartadas", "descartada"),
        });
        cmbEstado.SelectionChanged += (_, _) => PintarDatos();
        cmbSensor.Classes.Add("formulario");
        cmbSensor.Items.Add(new ComboBoxItem { Content = "Todos los sensores", Tag = null });
        cmbSensor.SelectedIndex = 0;
        cmbSensor.SelectionChanged += (_, _) => PintarDatos();

        PintarPeriodos();
        var filtros = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,240,240"), Margin = new Thickness(0, 0, 0, 20) };
        filtros.Children.Add(periodos);
        Grid.SetColumn(cmbEstado, 2);
        cmbEstado.Margin = new Thickness(12, 0, 0, 0);
        filtros.Children.Add(cmbEstado);
        Grid.SetColumn(cmbSensor, 3);
        cmbSensor.Margin = new Thickness(12, 0, 0, 0);
        filtros.Children.Add(cmbSensor);
        raiz.Children.Add(filtros);

        raiz.Children.Add(datos);

        reloj.Tick += (_, _) => _ = CargarAnomaliasAsync();
        reloj.Start();
        DetachedFromVisualTree += (_, _) =>
        {
            visible = false;
            reloj.Stop();
        };

        PintarDatos();
        _ = CargarAsync();
    }

    // Segmentos se dibuja con la opción activa fija: se rehace al cambiar de periodo
    private void PintarPeriodos() =>
        periodos.Content = UiCultivo.Segmentos(new[] { "Hoy", "7 días", "30 días", "Todo" }, periodo, elegido =>
        {
            periodo = elegido;
            PintarPeriodos();
            PintarDatos();
        });

    private async Task CargarAsync()
    {
        var tSensores = InicioService.SensoresAsync();
        var tLotes = TerritorioService.ListarLotesAsync();
        var rSensores = await tSensores;
        var rLotes = await tLotes;

        sensores = (rSensores.Dato ?? new List<SensorDto>()).ToDictionary(s => s.Id);
        lotes = (rLotes.Dato ?? new List<Lote>()).ToDictionary(l => l.Id, l => l.Nombre);

        cmbSensor.Items.Clear();
        cmbSensor.Items.Add(new ComboBoxItem { Content = "Todos los sensores", Tag = null });
        foreach (var s in sensores.Values.OrderBy(s => s.Nombre)) cmbSensor.Items.Add(new ComboBoxItem { Content = s.Nombre, Tag = s.Id });
        cmbSensor.SelectedIndex = 0;

        await CargarAnomaliasAsync();
    }

    private async Task CargarAnomaliasAsync()
    {
        var r = await AnomaliasService.ListarAsync();
        if (!visible) return;
        if (r.Ok) anomalias = r.Dato ?? new List<Anomalia>();
        MostrarError(r.Ok ? null : string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron cargar las anomalías." : r.Mensaje);
        cargando = false;
        PintarDatos();
    }

    private void MostrarError(string? mensaje)
    {
        lblError.Text = mensaje ?? string.Empty;
        lblError.IsVisible = !string.IsNullOrWhiteSpace(mensaje);
    }

    private List<Anomalia> Filtradas()
    {
        var desde = periodo switch
        {
            "Hoy" => DateTime.Today,
            "7 días" => DateTime.Today.AddDays(-6),
            "30 días" => DateTime.Today.AddDays(-29),
            _ => DateTime.MinValue,
        };
        var estado = VentanaModal.Valor(cmbEstado) as string;
        var sensorId = VentanaModal.Valor(cmbSensor) as int?;

        return anomalias
            .Where(a => (UiCultivo.FechaLocal(a.FechaAlerta) ?? DateTime.MinValue) >= desde)
            .Where(a => estado == null || a.Estado == estado)
            .Where(a => sensorId == null || a.SensorId == sensorId)
            .OrderByDescending(a => UiCultivo.FechaLocal(a.FechaAlerta) ?? DateTime.MinValue)
            .ToList();
    }

    private void PintarDatos()
    {
        datos.Children.Clear();
        var lista = Filtradas();

        var activas = lista.Count(a => a.Activa);
        var sensoresAfectados = lista.Select(a => a.SensorId).Distinct().Count();
        var resumen = UiDron.Rejilla(4, 12, new Control[]
        {
            UiDron.StatCard(Ico.Alerta, "Anomalías", UiDron.T(lista.Count.ToString(), 20, UiDron.Texto, FontWeight.Bold), $"Periodo: {periodo.ToLowerInvariant()}"),
            UiDron.StatCard(Ico.XCirculo, "Activas", UiDron.T(activas.ToString(), 20, UiDron.Texto, FontWeight.Bold),
                activas > 0 ? "Siguen fuera de rango" : "Ninguna abierta", activas > 0 ? "red" : "emerald"),
            UiDron.StatCard(Ico.CheckCirculo, "Normalizadas", UiDron.T(lista.Count(a => a.Estado == "normalizada").ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "emerald"),
            UiDron.StatCard(Ico.Satelite, "Sensores afectados", UiDron.T(sensoresAfectados.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "amber"),
        });
        resumen.Margin = new Thickness(0, 0, 0, 24);
        datos.Children.Add(resumen);

        if (cargando)
        {
            datos.Children.Add(UiDron.T("Cargando anomalías...", 14, UiDron.Muted));
            return;
        }

        if (lista.Count == 0)
        {
            datos.Children.Add(UiCultivo.Vacio(Ico.CheckCirculo, "Sin anomalías",
                anomalias.Count == 0
                    ? "Ningún sensor ha salido de su rango operativo."
                    : "No hay anomalías con estos filtros. Prueba con otro periodo, estado o sensor.", punteado: true));
            return;
        }

        var columnas = puedeGestionar
            ? new[] { "Fecha", "Sensor", "Lote", "Lectura", "Límite", "Estado", "" }
            : new[] { "Fecha", "Sensor", "Lote", "Lectura", "Límite", "Estado" };
        var anchos = puedeGestionar ? "1.2*,1.6*,1.2*,*,*,*,Auto" : "1.2*,1.6*,1.2*,*,*,*";

        var filas = lista.Select(a =>
        {
            var celdas = new List<Control>
            {
                UiCultivo.Celda(UiDron.FechaHora(a.FechaAlerta)),
                UiCultivo.Celda(NombreSensor(a.SensorId), UiDron.Texto, FontWeight.SemiBold),
                UiCultivo.Celda(NombreLote(a)),
                UiCultivo.Celda(Lectura(a), a.Activa ? "#B91C1C" : UiDron.Texto, FontWeight.SemiBold),
                UiCultivo.Celda((a.PorEncima ? "Máx. " : "Mín. ") + Medida(a.Umbral, a.SensorId)),
                BadgeEstado(a.Estado),
            };
            if (puedeGestionar)
            {
                celdas.Add(a.Activa
                    ? UiDron.Btn("Descartar", "ghost", Ico.X, true, () => _ = DescartarAsync(a))
                    : new Panel());
            }
            return celdas.ToArray();
        }).ToList();

        datos.Children.Add(UiCultivo.Tabla(columnas, anchos, filas));
    }

    private string NombreSensor(int id) => sensores.TryGetValue(id, out var s) ? s.Nombre : $"Sensor #{id}";

    private string NombreLote(Anomalia a)
    {
        var loteId = a.LoteId ?? (sensores.TryGetValue(a.SensorId, out var s) ? s.LoteId : null);
        return loteId is int id && lotes.TryGetValue(id, out var nombre) ? nombre : "—";
    }

    private string Medida(double valor, int sensorId)
    {
        var s = sensores.GetValueOrDefault(sensorId);
        var unidad = s?.Unidad ?? string.Empty;
        return $"{UiCultivo.Numero(valor, s?.Decimales ?? 1)} {unidad}".Trim();
    }

    private string Lectura(Anomalia a)
    {
        var texto = Medida(a.Valor, a.SensorId);
        return a.Estado == "normalizada" && a.ValorNormalizado is double v ? $"{texto} → {Medida(v, a.SensorId)}" : texto;
    }

    private static Border BadgeEstado(string estado) => estado switch
    {
        "activa" => UiDron.Badge("Activa", "#FEE2E2", "#B91C1C", Ico.Alerta),
        "normalizada" => UiDron.Badge("Normalizada", "#569058", "#FFFFFF"),
        _ => UiDron.Badge("Descartada", UiDron.MutedFondo, UiDron.Muted),
    };

    private async Task DescartarAsync(Anomalia a)
    {
        var r = await AnomaliasService.DescartarAsync(a.Id);
        if (!r.Ok)
        {
            MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo descartar la anomalía." : r.Mensaje);
            return;
        }
        await CargarAnomaliasAsync();
    }

    private async Task ExportarAsync()
    {
        if (TopLevel.GetTopLevel(this) is not TopLevel ventana) return;
        var lista = Filtradas();
        if (lista.Count == 0)
        {
            MostrarError("No hay anomalías para exportar con estos filtros.");
            return;
        }

        var archivo = await ventana.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Exportar anomalías",
            SuggestedFileName = $"anomalias-agrosoft-{DateTime.Now:yyyy-MM-dd}.csv",
            DefaultExtension = "csv",
            FileTypeChoices = new[] { new FilePickerFileType("CSV (Excel)") { Patterns = new[] { "*.csv" } } },
        });
        if (archivo == null) return;

        // Punto y coma y BOM: así Excel en español abre las columnas y las tildes bien
        var csv = new StringBuilder();
        csv.AppendLine("Fecha;Sensor;Lote;Valor;Unidad;Tipo de límite;Límite;Estado;Valor al normalizarse;Resuelta");
        foreach (var a in lista)
        {
            var s = sensores.GetValueOrDefault(a.SensorId);
            csv.AppendLine(string.Join(';', new[]
            {
                UiDron.FechaHora(a.FechaAlerta),
                NombreSensor(a.SensorId),
                NombreLote(a),
                a.Valor.ToString(Colombia),
                s?.Unidad ?? string.Empty,
                a.PorEncima ? "Máximo" : "Mínimo",
                a.Umbral.ToString(Colombia),
                a.Estado,
                a.ValorNormalizado?.ToString(Colombia) ?? string.Empty,
                string.IsNullOrWhiteSpace(a.ResueltaEn) ? string.Empty : UiDron.FechaHora(a.ResueltaEn),
            }.Select(Celda)));
        }

        try
        {
            await using var flujo = await archivo.OpenWriteAsync();
            await using var escritor = new StreamWriter(flujo, new UTF8Encoding(true));
            await escritor.WriteAsync(csv.ToString());
            MostrarError(null);
        }
        catch (Exception ex)
        {
            MostrarError($"No se pudo guardar el archivo: {ex.Message}");
        }
    }

    private static string Celda(string valor) =>
        valor.Contains(';') || valor.Contains('"') || valor.Contains('\n') ? $"\"{valor.Replace("\"", "\"\"")}\"" : valor;
}
