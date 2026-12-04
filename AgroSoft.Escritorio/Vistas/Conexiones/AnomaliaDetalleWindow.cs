using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Conexiones;

public class AnomaliaDetalleWindow : VentanaModal
{
    private readonly Anomalia anomalia;
    private readonly Border contenedorGrafica = new() { MinHeight = 200 };

    public AnomaliaDetalleWindow(Anomalia anomalia, List<LecturaSensor>? lecturas) : base("Detalle de la anomalía")
    {
        this.anomalia = anomalia;
        Width = 460;

        var fecha = UiDron.T($"{UiConexion.Dia(anomalia.Fecha)} · {UiConexion.Hora(anomalia.Fecha)}", 12, UiDron.Muted);
        fecha.Margin = new Thickness(0, -4, 0, 0);
        Cuerpo.Children.Add(fecha);

        var resumen = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var textos = new StackPanel { Spacing = 4 };
        textos.Children.Add(UiDron.T(anomalia.Titulo, 16, UiDron.Texto, FontWeight.Bold));
        textos.Children.Add(UiDron.T($"{anomalia.SensorNombre} · {anomalia.Ubicacion}", 13, UiDron.Muted));
        resumen.Children.Add(textos);
        var nivel = UiConexion.BadgeNivel(anomalia.Nivel);
        nivel.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(nivel, 1);
        resumen.Children.Add(nivel);
        Cuerpo.Children.Add(new Border
        {
            Background = UiDron.C(anomalia.Nivel == "Muy bajo" ? "#EFF6FF" : anomalia.Nivel == "Nula" ? "#F3F4F6" : "#FDECEE"),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16),
            Child = resumen,
        });

        var info = new StackPanel { Spacing = 10 };
        info.Children.Add(UiDron.T("Información registrada", 14, UiDron.Texto, FontWeight.Bold));
        info.Children.Add(Fila("Tipo de sensor", UiConexion.BadgeTipo(anomalia.Medida, anomalia.Sensor)));
        info.Children.Add(Fila("Valor registrado", UiDron.T(anomalia.Valor, 14, UiDron.Texto, FontWeight.Bold, false)));
        info.Children.Add(Fila("Rango permitido", UiDron.T(anomalia.Rango, 14, UiDron.Texto, null, false)));
        info.Children.Add(Fila("Umbral superado", UiDron.T(UiConexion.ConUnidad(anomalia.Alerta.Umbral, anomalia.Decimales, anomalia.Unidad), 14, UiDron.Texto, null, false)));
        info.Children.Add(Fila("Estado", UiConexion.BadgeEstado(anomalia.Resuelta)));
        Cuerpo.Children.Add(Caja(info));

        var grafica = new StackPanel { Spacing = 8 };
        grafica.Children.Add(UiDron.T("Lectura alrededor del evento", 14, UiDron.Texto, FontWeight.Bold));
        grafica.Children.Add(contenedorGrafica);
        Cuerpo.Children.Add(Caja(grafica));
        PintarGrafica(lecturas);

        if (!anomalia.Resuelta)
        {
            var marcar = UiDron.Btn("Marcar como resuelta", "primary", Ico.CheckCirculo, clic: () =>
            {
                ConexionesLocal.MarcarResuelta(anomalia.Alerta.Id);
                Close(true);
            });
            marcar.HorizontalAlignment = HorizontalAlignment.Stretch;
            Cuerpo.Children.Add(marcar);
        }

        if (lecturas == null && anomalia.Sensor != null) _ = CargarAsync(anomalia.Sensor.Id);
    }

    private async Task CargarAsync(int sensorId)
    {
        contenedorGrafica.Child = UiDron.T("Cargando lecturas...", 13, UiDron.Muted);
        var r = await ConexionesService.LecturasAsync(sensorId);
        PintarGrafica(r.Ok ? r.Dato ?? new List<LecturaSensor>() : new List<LecturaSensor>());
    }

    private void PintarGrafica(List<LecturaSensor>? lecturas)
    {
        if (lecturas == null) return;
        var centro = anomalia.Fecha;
        var cercanas = lecturas
            .Select(l => (Fecha: l.Fecha, Valor: l.Numero))
            .Where(l => l.Fecha.HasValue && l.Valor.HasValue && Math.Abs((l.Fecha!.Value - centro).TotalMinutes) <= 45)
            .Select(l => (Fecha: l.Fecha!.Value, Valor: l.Valor!.Value))
            .ToList();
        cercanas.Add((centro, anomalia.Alerta.Valor));
        cercanas = cercanas.OrderBy(l => l.Fecha).ToList();

        var desde = centro.AddMinutes(-40);
        var etiquetas = new List<string>();
        var valores = new List<double?>();
        var marcador = 0;
        for (var i = 0; i <= 8; i++)
        {
            var inicio = desde.AddMinutes(i * 10);
            var grupo = cercanas.Where(l => l.Fecha >= inicio.AddMinutes(-5) && l.Fecha < inicio.AddMinutes(5)).ToList();
            etiquetas.Add(inicio.ToString("HH:mm"));
            if (i == 4)
            {
                valores.Add(anomalia.Alerta.Valor);
                marcador = i;
            }
            else valores.Add(grupo.Count == 0 ? (double?)null : grupo.Average(g => g.Valor));
        }

        var serie = new SerieSensor(UiConexion.NombreMedida(anomalia.Medida, anomalia.Sensor), UiConexion.ColorSerie(anomalia.Medida),
            valores.ToArray(), false, UiConexion.Unidad(anomalia.Unidad));
        contenedorGrafica.Child = new GraficaSensores(etiquetas.ToArray(), new List<SerieSensor> { serie }, 200,
            anomalia.Sensor?.ValorMinimoSensor, anomalia.Sensor?.ValorMaximoSensor, false, marcador, "Anomalía");
    }

    private static Control Fila(string etiqueta, Control valor)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        grid.Children.Add(UiDron.T(etiqueta, 13, UiDron.Muted));
        valor.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(valor, 1);
        grid.Children.Add(valor);
        return grid;
    }

    private static Border Caja(Control hijo) => new()
    {
        BorderBrush = UiDron.C(UiDron.Borde),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(12),
        Padding = new Thickness(16),
        Child = hijo,
    };
}
