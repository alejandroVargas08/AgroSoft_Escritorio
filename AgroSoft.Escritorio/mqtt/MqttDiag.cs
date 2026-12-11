using System;
using System.Diagnostics;
using System.IO;
using AgroSoft.Escritorio.Api;

namespace AgroSoft.Escritorio.Mqtt
{
    /// <summary>
    /// Log del flujo MQTT (conexión, suscripción, cada mensaje recibido y las pruebas de "Probar conexión").
    /// Escribe en la ventana de salida del depurador y en %APPDATA%\AgroSoft\diag-mqtt.log
    /// (la app es WinExe, así que la consola de "dotnet run" no muestra Console.WriteLine).
    /// Nunca se escriben contraseñas: los parámetros de conexión (<see cref="ParametrosMqtt"/>) no las contienen.
    /// </summary>
    internal static class MqttDiag
    {
        private static readonly object Candado = new();

        public static string Ruta => Path.Combine(Preferencias.Carpeta, "diag-mqtt.log");

        public static void Log(string texto)
        {
            var linea = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [MQTT] {texto}";
            Debug.WriteLine(linea);
            Console.WriteLine(linea);
            try
            {
                lock (Candado)
                {
                    Directory.CreateDirectory(Preferencias.Carpeta);
                    File.AppendAllText(Ruta, linea + Environment.NewLine);
                }
            }
            catch (Exception) { }
        }

        public static void Error(string texto) => Log("ERROR " + texto);
    }
}
