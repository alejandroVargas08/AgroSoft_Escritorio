using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace AgroSoft.Escritorio.Vistas.Conexiones;

public static class ExportadorAnomalias
{
    private static readonly string[] Columnas = { "Fecha", "Hora", "Anomalía", "Tipo de sensor", "Sensor", "Ubicación", "Valor registrado", "Rango permitido", "Nivel", "Estado" };

    private static string[] Fila(Anomalia a) => new[]
    {
        UiConexion.Dia(a.Fecha),
        UiConexion.Hora(a.Fecha),
        a.Titulo,
        UiConexion.NombreMedida(a.Medida, a.Sensor),
        a.SensorNombre,
        a.Ubicacion,
        a.Valor,
        a.Rango,
        a.Nivel,
        a.Estado,
    };

    public static byte[] Csv(IEnumerable<Anomalia> anomalias)
    {
        static string Escapar(string v) => v.Contains(';') || v.Contains('"') || v.Contains('\n') ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(";", Columnas.Select(Escapar)));
        foreach (var a in anomalias) sb.AppendLine(string.Join(";", Fila(a).Select(Escapar)));
        var preambulo = Encoding.UTF8.GetPreamble();
        var cuerpo = Encoding.UTF8.GetBytes(sb.ToString());
        return preambulo.Concat(cuerpo).ToArray();
    }

    public static byte[] Pdf(IReadOnlyList<Anomalia> anomalias, string filtros)
    {
        const double ancho = 842;
        const double alto = 595;
        const double margen = 36;
        double[] anchos = { 58, 50, 120, 72, 56, 92, 70, 92, 52, 50 };
        var filasPorPagina = 26;

        var paginas = new List<string>();
        var total = Math.Max(1, (int)Math.Ceiling(anomalias.Count / (double)filasPorPagina));
        for (var p = 0; p < total; p++)
        {
            var sb = new StringBuilder();
            var y = alto - margen;
            Texto(sb, "F2", 16, margen, y - 6, "Registro de anomalías · AgroSoft");
            y -= 26;
            Texto(sb, "F1", 9, margen, y, $"Generado: {DateTime.Now.ToString("dd/MM/yyyy hh:mm tt", new CultureInfo("es-CO"))}   ·   {filtros}   ·   {anomalias.Count} registro(s)");
            y -= 22;

            sb.Append("0.91 0.94 0.90 rg ").Append(N(margen)).Append(' ').Append(N(y - 5)).Append(' ').Append(N(ancho - margen * 2)).Append(" 18 re f\n");
            var x = margen + 4;
            for (var c = 0; c < Columnas.Length; c++)
            {
                Texto(sb, "F2", 8, x, y, Columnas[c]);
                x += anchos[c];
            }
            y -= 20;

            var bloque = anomalias.Skip(p * filasPorPagina).Take(filasPorPagina).ToList();
            if (bloque.Count == 0) Texto(sb, "F1", 10, margen + 4, y, "No hay anomalías para los filtros seleccionados.");
            for (var i = 0; i < bloque.Count; i++)
            {
                if (i % 2 == 1)
                    sb.Append("0.97 0.98 0.97 rg ").Append(N(margen)).Append(' ').Append(N(y - 5)).Append(' ').Append(N(ancho - margen * 2)).Append(" 17 re f\n");
                var celdas = Fila(bloque[i]);
                x = margen + 4;
                for (var c = 0; c < celdas.Length; c++)
                {
                    Texto(sb, "F1", 8, x, y, Recortar(celdas[c], anchos[c] - 6, 8));
                    x += anchos[c];
                }
                y -= 18;
            }
            Texto(sb, "F1", 8, ancho - margen - 60, margen - 14, $"Página {p + 1} de {total}");
            paginas.Add(sb.ToString());
        }

        return Armar(paginas, ancho, alto);
    }

    private static string N(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    private static void Texto(StringBuilder sb, string fuente, double tamano, double x, double y, string texto)
    {
        sb.Append("0.10 0.18 0.10 rg BT /").Append(fuente).Append(' ').Append(N(tamano)).Append(" Tf ")
          .Append(N(x)).Append(' ').Append(N(y)).Append(" Td (").Append(Escapar(texto)).Append(") Tj ET\n");
    }

    private static string Recortar(string texto, double ancho, double tamano)
    {
        var maximo = (int)(ancho / (tamano * 0.5));
        return texto.Length <= maximo ? texto : texto[..Math.Max(maximo - 1, 1)] + "…";
    }

    private static string Escapar(string texto)
    {
        var sb = new StringBuilder();
        foreach (var ch in texto)
        {
            switch (ch)
            {
                case '(':
                case ')':
                case '\\':
                    sb.Append('\\').Append(ch);
                    break;
                case '–':
                    sb.Append('-');
                    break;
                case '·':
                    sb.Append("\\267");
                    break;
                case '…':
                    sb.Append("\\205");
                    break;
                case '°':
                    sb.Append("\\260");
                    break;
                default:
                    if (ch < 128) sb.Append(ch);
                    else if (ch < 256) sb.Append('\\').Append(Convert.ToString(ch, 8).PadLeft(3, '0'));
                    else sb.Append('?');
                    break;
            }
        }
        return sb.ToString();
    }

    private static byte[] Armar(List<string> paginas, double ancho, double alto)
    {
        var objetos = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            string.Empty,
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>",
        };
        var hijos = new List<int>();
        foreach (var contenido in paginas)
        {
            var bytes = Encoding.ASCII.GetByteCount(contenido);
            objetos.Add($"<< /Length {bytes} >>\nstream\n{contenido}endstream");
            var flujo = objetos.Count;
            objetos.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {N(ancho)} {N(alto)}] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {flujo} 0 R >>");
            hijos.Add(objetos.Count);
        }
        objetos[1] = $"<< /Type /Pages /Kids [{string.Join(" ", hijos.Select(h => $"{h} 0 R"))}] /Count {hijos.Count} >>";

        using var ms = new MemoryStream();
        var desplazamientos = new List<long>();
        void Escribir(string s)
        {
            var b = Encoding.ASCII.GetBytes(s);
            ms.Write(b, 0, b.Length);
        }
        Escribir("%PDF-1.4\n");
        for (var i = 0; i < objetos.Count; i++)
        {
            desplazamientos.Add(ms.Position);
            Escribir($"{i + 1} 0 obj\n{objetos[i]}\nendobj\n");
        }
        var xref = ms.Position;
        Escribir($"xref\n0 {objetos.Count + 1}\n0000000000 65535 f \n");
        foreach (var d in desplazamientos) Escribir($"{d:D10} 00000 n \n");
        Escribir($"trailer\n<< /Size {objetos.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return ms.ToArray();
    }
}
