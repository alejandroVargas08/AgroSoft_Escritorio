using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Api;

public static class AvisosEnVivo
{
    private static readonly HashSet<int> Vistos = new();
    private static DispatcherTimer? reloj;
    private static bool primeraConsulta = true;
    private static bool consultando;
    private static string firma = string.Empty;

    public static int NoLeidas { get; private set; }

    public static List<Notificacion> Ultimas { get; private set; } = new();

    public static event Action? Cambio;

    public static event Action<List<Notificacion>>? Nuevas;

    public static void Iniciar()
    {
        Detener();
        Vistos.Clear();
        primeraConsulta = true;
        firma = string.Empty;
        NoLeidas = 0;
        Ultimas = new List<Notificacion>();
        reloj = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        reloj.Tick += (_, _) => _ = RefrescarAsync();
        reloj.Start();
        _ = RefrescarAsync();
    }

    public static void Detener()
    {
        reloj?.Stop();
        reloj = null;
    }

    public static async Task RefrescarAsync()
    {
        if (consultando || SesionActual.Usuario is not { } sesion) return;
        consultando = true;
        try
        {
            var r = await NotificacionesService.ListarAsync(sesion.Id);
            if (!r.Ok || reloj == null) return;

            var lista = r.Dato ?? new List<Notificacion>();
            var nuevas = lista.Where(n => !Vistos.Contains(n.Id)).ToList();
            foreach (var n in nuevas) Vistos.Add(n.Id);

            Ultimas = lista;
            NoLeidas = lista.Count(n => !n.Leida);
            var nuevaFirma = string.Join(",", lista.Select(n => $"{n.Id}{(n.Leida ? "l" : "n")}"));
            var cambio = nuevaFirma != firma;
            firma = nuevaFirma;

            if (cambio) Cambio?.Invoke();
            if (!primeraConsulta && nuevas.Count > 0) Nuevas?.Invoke(nuevas.Where(n => !n.Leida).ToList());
            primeraConsulta = false;
        }
        finally
        {
            consultando = false;
        }
    }
}
