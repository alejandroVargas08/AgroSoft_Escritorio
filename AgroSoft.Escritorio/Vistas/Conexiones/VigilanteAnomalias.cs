using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.Conexiones;

/// <summary>
/// RF30 — Avisos emergentes: mientras la app está abierta revisa cada 30 s si
/// apareció una anomalía nueva y la muestra en la esquina, esté donde esté el
/// usuario. Las que ya existían al abrir la app no se avisan.
/// </summary>
public sealed class VigilanteAnomalias
{
    private readonly WindowNotificationManager avisos;
    private readonly Action abrirAnomalias;
    private readonly DispatcherTimer reloj = new() { Interval = TimeSpan.FromSeconds(30) };
    private readonly HashSet<int> conocidas = new();
    private Dictionary<int, SensorDto> sensores = new();
    private bool primeraVez = true;
    private bool revisando;

    public VigilanteAnomalias(TopLevel ventana, Action abrirAnomalias)
    {
        avisos = new WindowNotificationManager(ventana) { Position = NotificationPosition.TopRight, MaxItems = 3 };
        this.abrirAnomalias = abrirAnomalias;
        reloj.Tick += (_, _) => _ = RevisarAsync();
    }

    public void Iniciar()
    {
        reloj.Start();
        _ = RevisarAsync();
    }

    public void Detener() => reloj.Stop();

    private async Task RevisarAsync()
    {
        if (revisando) return;
        revisando = true;
        try
        {
            var r = await AnomaliasService.ListarAsync("activa");
            if (!r.Ok || r.Dato == null) return;

            var nuevas = r.Dato.Where(a => conocidas.Add(a.Id)).ToList();
            if (primeraVez)
            {
                primeraVez = false;
                return;
            }
            if (nuevas.Count == 0) return;

            if (nuevas.Any(a => !sensores.ContainsKey(a.SensorId)))
            {
                var rs = await InicioService.SensoresAsync();
                if (rs.Ok && rs.Dato != null) sensores = rs.Dato.ToDictionary(s => s.Id);
            }

            foreach (var a in nuevas.Take(3))
            {
                var s = sensores.GetValueOrDefault(a.SensorId);
                var nombre = s?.Nombre ?? $"Sensor #{a.SensorId}";
                var unidad = s?.Unidad ?? string.Empty;
                var decimales = s?.Decimales ?? 1;
                var mensaje = $"{nombre}: {UiCultivo.Numero(a.Valor, decimales)} {unidad} " +
                              $"({(a.PorEncima ? "por encima del máximo" : "por debajo del mínimo")} {UiCultivo.Numero(a.Umbral, decimales)} {unidad})".Replace("  ", " ");
                avisos.Show(new Notification("Nueva anomalía", mensaje, NotificationType.Warning, TimeSpan.FromSeconds(10), abrirAnomalias));
            }
            if (nuevas.Count > 3)
            {
                avisos.Show(new Notification("Nuevas anomalías", $"Y {nuevas.Count - 3} más. Ábrelas en Anomalías.", NotificationType.Warning, TimeSpan.FromSeconds(10), abrirAnomalias));
            }
        }
        catch
        {
            // Un fallo de red no debe molestar al usuario: se reintenta en el siguiente ciclo
        }
        finally
        {
            revisando = false;
        }
    }
}
