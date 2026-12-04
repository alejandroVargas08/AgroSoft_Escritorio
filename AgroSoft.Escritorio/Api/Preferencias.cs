using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace AgroSoft.Escritorio.Api
{
    public static class Preferencias
    {
        private const string Variable = "AGROSOFT_API_URL";

        public static string Carpeta => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AgroSoft");

        private static string ArchivoUsuario => Path.Combine(Carpeta, "preferencias.json");

        public static bool TryNormalizar(string? texto, out string url)
        {
            url = string.Empty;
            var limpio = texto?.Trim();
            if (string.IsNullOrEmpty(limpio)) return false;
            if (!Uri.TryCreate(limpio, UriKind.Absolute, out var uri)) return false;
            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return false;
            url = limpio.EndsWith('/') ? limpio : limpio + "/";
            return true;
        }

        public static (string Url, string Origen) ResolverUrl()
        {
            if (TryNormalizar(Environment.GetEnvironmentVariable(Variable), out var deEntorno))
                return (deEntorno, $"Variable de entorno {Variable}");

            if (TryNormalizar(LeerPreferenciaUsuario(), out var preferida))
                return (preferida, "Preferencias del usuario");

            if (TryNormalizar(LeerDeEnv(Variable), out var deArchivo))
                return (deArchivo, "Archivo .env");

            return (string.Empty, "Sin configurar");
        }

        public static string? GuardarApiUrl(string? url)
        {
            try
            {
                if (url == null)
                {
                    if (File.Exists(ArchivoUsuario)) File.Delete(ArchivoUsuario);
                    return null;
                }

                Directory.CreateDirectory(Carpeta);
                var contenido = JsonSerializer.Serialize(new { apiUrl = url }, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(ArchivoUsuario, contenido);
                return null;
            }
            catch (Exception ex)
            {
                return $"No se pudo guardar la preferencia: {ex.Message}";
            }
        }

        private static string? LeerPreferenciaUsuario()
        {
            if (!File.Exists(ArchivoUsuario)) return null;
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(ArchivoUsuario));
                return doc.RootElement.TryGetProperty("apiUrl", out var valor) ? valor.GetString() : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static IEnumerable<string> RutasEnv()
        {
            var vistas = new HashSet<string>();
            foreach (var inicio in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            {
                var carpeta = new DirectoryInfo(inicio);
                for (var nivel = 0; nivel < 6 && carpeta != null; nivel++, carpeta = carpeta.Parent)
                {
                    var ruta = Path.Combine(carpeta.FullName, ".env");
                    if (vistas.Add(ruta)) yield return ruta;
                }
            }
        }

        /// <summary>Lee una variable de entorno o, si no está, del archivo .env.</summary>
        public static string? Valor(string clave) =>
            Environment.GetEnvironmentVariable(clave) is { Length: > 0 } entorno ? entorno.Trim() : LeerDeEnv(clave);

        internal static string? LeerDeEnv(string clave)
        {
            foreach (var ruta in RutasEnv())
            {
                if (!File.Exists(ruta)) continue;
                try
                {
                    foreach (var linea in File.ReadAllLines(ruta))
                    {
                        var texto = linea.Trim();
                        if (texto.Length == 0 || texto.StartsWith('#')) continue;
                        if (texto.StartsWith("export ", StringComparison.Ordinal)) texto = texto[7..].TrimStart();

                        var igual = texto.IndexOf('=');
                        if (igual <= 0) continue;
                        if (!texto[..igual].Trim().Equals(clave, StringComparison.Ordinal)) continue;

                        var valor = texto[(igual + 1)..].Trim();
                        if (valor.Length >= 2 && (valor[0] == '"' || valor[0] == '\'') && valor[^1] == valor[0])
                            valor = valor[1..^1];
                        if (valor.Length > 0) return valor;
                    }
                }
                catch (Exception)
                {
                }
            }
            return null;
        }
    }
}
