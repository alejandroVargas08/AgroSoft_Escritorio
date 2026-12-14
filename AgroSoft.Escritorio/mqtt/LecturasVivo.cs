using System;
using System.Collections.Generic;
using System.Linq;

namespace AgroSoft.Escritorio.Mqtt
{
    /// <summary>Un punto de la gráfica: hora en UTC, valor y, si es un promedio, cuántos minutos cubre (0: lectura cruda).</summary>
    public readonly record struct PuntoLectura(DateTime Utc, double Valor, int Minutos = 0);

    /// <summary>
    /// Lecturas recientes de la estación, solo en memoria, para los modos "En vivo" y "Por minuto" de la gráfica.
    /// <list type="bullet">
    /// <item>Crudas: buffer circular de <see cref="CapacidadVivo"/> lecturas por medida (≈ 10 min a una cada 2 s).</item>
    /// <item>Por minuto: promedios de <see cref="MinutosPorPunto"/> min de las últimas <see cref="VentanaPorMinuto"/>.</item>
    /// </list>
    /// Lo alimenta <see cref="MuestreoLecturas"/> con cada mensaje MQTT de la estación (ya filtrado por tópico).
    /// </summary>
    public static class LecturasVivo
    {
        /// <summary>Lecturas crudas que se conservan por medida.</summary>
        public const int CapacidadVivo = 300;

        /// <summary>Ventana del modo "En vivo".</summary>
        public static readonly TimeSpan VentanaVivo = TimeSpan.FromMinutes(10);

        /// <summary>Minutos de cada promedio del modo "Por minuto". Debe dividir 60.</summary>
        public const int MinutosPorPunto = 1;

        /// <summary>Ventana del modo "Por minuto".</summary>
        public static readonly TimeSpan VentanaPorMinuto = TimeSpan.FromHours(2);

        private static readonly TimeSpan Paso = TimeSpan.FromMinutes(MinutosPorPunto);

        private sealed class Cubeta
        {
            public DateTime Inicio;
            public double Suma;
            public int Muestras;
        }

        private static readonly object Candado = new();
        private static readonly Dictionary<string, Queue<PuntoLectura>> crudas = new();
        private static readonly Dictionary<string, LinkedList<Cubeta>> minutos = new();

        public static void Agregar(LecturaTelemetria lectura)
        {
            var utc = lectura.Fecha.ToUniversalTime();
            var inicio = new DateTime(utc.Ticks / Paso.Ticks * Paso.Ticks, DateTimeKind.Utc);
            var limite = inicio - VentanaPorMinuto;
            lock (Candado)
            {
                foreach (var (medida, valor) in lectura.Valores)
                {
                    if (!double.IsFinite(valor)) continue;

                    if (!crudas.TryGetValue(medida, out var cola)) crudas[medida] = cola = new Queue<PuntoLectura>(CapacidadVivo + 1);
                    cola.Enqueue(new PuntoLectura(utc, valor));
                    while (cola.Count > CapacidadVivo) cola.Dequeue();

                    if (!minutos.TryGetValue(medida, out var lista)) minutos[medida] = lista = new LinkedList<Cubeta>();
                    if (lista.Last?.Value is { } ultima && ultima.Inicio == inicio)
                    {
                        ultima.Suma += valor;
                        ultima.Muestras++;
                    }
                    else if (lista.Last == null || lista.Last.Value.Inicio < inicio)
                    {
                        lista.AddLast(new Cubeta { Inicio = inicio, Suma = valor, Muestras = 1 });
                    }
                    while (lista.First != null && lista.First.Value.Inicio < limite) lista.RemoveFirst();
                }
            }
        }

        /// <summary>Lecturas crudas de <paramref name="medida"/> desde <paramref name="desdeUtc"/>, en orden.</summary>
        public static List<PuntoLectura> Crudas(string medida, DateTime desdeUtc)
        {
            lock (Candado)
                return crudas.TryGetValue(medida, out var cola) ? cola.Where(p => p.Utc >= desdeUtc).ToList() : new List<PuntoLectura>();
        }

        /// <summary>Promedios por minuto (el último, a medias) desde <paramref name="desdeUtc"/>; cada punto va en el inicio de su minuto.</summary>
        public static List<PuntoLectura> PorMinuto(string medida, DateTime desdeUtc)
        {
            lock (Candado)
                return minutos.TryGetValue(medida, out var lista)
                    ? lista.Where(c => c.Inicio >= desdeUtc).Select(c => new PuntoLectura(c.Inicio, Math.Round(c.Suma / c.Muestras, 3), MinutosPorPunto)).ToList()
                    : new List<PuntoLectura>();
        }

        /// <summary>Inicio del minuto más antiguo que hay en memoria (para completar con el historial lo anterior).</summary>
        public static DateTime? PrimerMinuto(string medida)
        {
            lock (Candado)
                return minutos.TryGetValue(medida, out var lista) ? lista.First?.Value.Inicio : null;
        }
    }
}
