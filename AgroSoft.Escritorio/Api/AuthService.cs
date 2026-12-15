using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public enum RolUsuario { Administrador, Instructor, Aprendiz, Usuario }

    public class Sesion
    {
        public int Id { get; init; }
        public string Nombre { get; init; } = string.Empty;
        public string NombreCompleto { get; init; } = string.Empty;
        public string Correo { get; init; } = string.Empty;
        public IReadOnlyList<string> Permisos { get; init; } = Array.Empty<string>();

        public bool Puede(string permiso) => Permisos.Contains(permiso);
        public bool EsAdministrador => Puede("usuarios.gestionar");
        public RolUsuario Rol => EsAdministrador ? RolUsuario.Administrador
            : Puede("actividades.asignar") ? RolUsuario.Instructor
            : Puede("actividades.ejecutar") ? RolUsuario.Aprendiz
            : RolUsuario.Usuario;
    }

    public static class SesionActual
    {
        public static Sesion? Usuario { get; private set; }

        public static void Iniciar(Sesion sesion, string token)
        {
            Usuario = sesion;
            ApiCliente.FijarToken(token);
            Mqtt.RegistroLecturas.Instancia.Iniciar();
        }

        public static void Cerrar()
        {
            Mqtt.RegistroLecturas.Instancia.Detener();
            Usuario = null;
            ApiCliente.FijarToken(null);
        }
    }

    public enum TipoResultadoLogin { Exito, RequiereCodigo, Error }

    public class ResultadoLogin
    {
        public TipoResultadoLogin Tipo { get; init; }
        public string Mensaje { get; init; } = string.Empty;
        public string Correo { get; init; } = string.Empty;
        public Sesion? Sesion { get; init; }
    }

    public static class AuthService
    {
        private class UsuarioLogin
        {
            public int Id { get; set; }
            public string Nombre { get; set; } = string.Empty;
            public string Correo { get; set; } = string.Empty;
        }

        private class MiAcceso
        {
            public int Id { get; set; }
            public List<string> Permisos { get; set; } = new();
        }

        public static Task<ResultadoLogin> IniciarSesionAsync(string correo, string password) =>
            ProcesarAsync("usuarios/login", new { correo = correo.Trim(), password }, correo.Trim());

        public static Task<RespuestaApi<object>> RegistrarAsync(object datos) =>
            ApiCliente.PostAsync<object>("usuarios/registro", datos);

        public static Task<ResultadoLogin> VerificarCodigoAsync(string correo, string codigo) =>
            ProcesarAsync("usuarios/login/dos-pasos", new { correo = correo.Trim(), codigo = codigo.Trim() }, correo.Trim());

        public static Task<ResultadoLogin> IniciarSesionRostroAsync(string correo, string[] fotos) =>
            ProcesarAsync("usuarios/login-rostro", new { correo = correo.Trim(), imagenes = fotos }, correo.Trim());

        public static Task<ResultadoLogin> IniciarSesionBiometricoAsync(string correo, string metodo, double confianza) =>
            ProcesarAsync("usuarios/login-biometrico", new { correo = correo.Trim(), metodo, confianza = Math.Round(confianza, 4) }, correo.Trim());

        private static async Task<ResultadoLogin> ProcesarAsync(string ruta, object cuerpo, string correo)
        {
            ApiCliente.FijarToken(null);
            var r = await ApiCliente.PostAsync<JsonElement>(ruta, cuerpo);
            if (!r.Ok) return Error(r.Mensaje);

            var datos = r.Dato;
            if (datos.ValueKind != JsonValueKind.Object) return Error("El servidor no devolvió una respuesta válida.");
            if (datos.TryGetProperty("requiereDosPasos", out var dosPasos) && dosPasos.ValueKind == JsonValueKind.True)
            {
                return new ResultadoLogin
                {
                    Tipo = TipoResultadoLogin.RequiereCodigo,
                    Correo = datos.TryGetProperty("correo", out var c) ? c.GetString() ?? correo : correo,
                    Mensaje = datos.TryGetProperty("message", out var m)
                        ? m.GetString() ?? string.Empty
                        : "Te enviamos un código a tu correo para completar el inicio de sesión.",
                };
            }

            if (!datos.TryGetProperty("access_token", out var tokenJson) || tokenJson.GetString() is not { Length: > 0 } token)
            {
                return Error("El servidor no devolvió el token de acceso.");
            }
            var usuario = datos.TryGetProperty("usuario", out var u) ? u.Deserialize<UsuarioLogin>(ApiCliente.Json) : null;
            if (usuario == null) return Error("El servidor no devolvió los datos del usuario.");

            ApiCliente.FijarToken(token);
            var acceso = await ApiCliente.GetAsync<MiAcceso>("mi-acceso");
            if (!acceso.Ok)
            {
                ApiCliente.FijarToken(null);
                return Error(acceso.Mensaje);
            }

            var nombre = usuario.Nombre.Trim();
            var sesion = new Sesion
            {
                Id = usuario.Id,
                Nombre = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? nombre,
                NombreCompleto = nombre,
                Correo = usuario.Correo,
                Permisos = acceso.Dato?.Permisos ?? new List<string>(),
            };
            SesionActual.Iniciar(sesion, token);
            return new ResultadoLogin { Tipo = TipoResultadoLogin.Exito, Sesion = sesion };
        }

        private static ResultadoLogin Error(string mensaje) => new() { Tipo = TipoResultadoLogin.Error, Mensaje = mensaje };
    }
}
