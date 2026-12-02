using System;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.AgroBot;

public static class Animacion
{
    public static void EnBucle(Control control, Action<double> paso)
    {
        var reloj = new Stopwatch();
        var temporizador = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        temporizador.Tick += (_, _) => paso(reloj.Elapsed.TotalSeconds);
        control.AttachedToVisualTree += (_, _) =>
        {
            reloj.Restart();
            paso(0);
            temporizador.Start();
        };
        control.DetachedFromVisualTree += (_, _) =>
        {
            temporizador.Stop();
            reloj.Stop();
        };
    }
}
