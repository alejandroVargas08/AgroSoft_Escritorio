using System;
using System.IO;
using System.Runtime.InteropServices;
using Avalonia.Platform;

namespace AgroSoft.Escritorio.Plataforma;

public static class IconoMac
{
    private const string ObjC = "/usr/lib/libobjc.A.dylib";

    [DllImport(ObjC)]
    private static extern IntPtr objc_getClass(string nombre);

    [DllImport(ObjC)]
    private static extern IntPtr sel_registerName(string nombre);

    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    private static extern IntPtr Enviar(IntPtr receptor, IntPtr selector);

    [DllImport(ObjC, EntryPoint = "objc_msgSend")]
    private static extern IntPtr Enviar(IntPtr receptor, IntPtr selector, IntPtr argumento);

    public static void Aplicar(string recurso)
    {
        if (!OperatingSystem.IsMacOS()) return;

        try
        {
            var archivo = Path.Combine(Path.GetTempPath(), "agrosoft-icono.png");
            using (var origen = AssetLoader.Open(new Uri(recurso)))
            using (var destino = File.Create(archivo))
            {
                origen.CopyTo(destino);
            }

            var ruta = Marshal.StringToCoTaskMemUTF8(archivo);
            try
            {
                var texto = Enviar(objc_getClass("NSString"), sel_registerName("stringWithUTF8String:"), ruta);
                var imagen = Enviar(objc_getClass("NSImage"), sel_registerName("alloc"));
                imagen = Enviar(imagen, sel_registerName("initWithContentsOfFile:"), texto);
                if (imagen == IntPtr.Zero) return;

                var aplicacion = Enviar(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));
                Enviar(aplicacion, sel_registerName("setApplicationIconImage:"), imagen);
            }
            finally
            {
                Marshal.FreeCoTaskMem(ruta);
            }
        }
        catch (Exception)
        {
        }
    }
}
