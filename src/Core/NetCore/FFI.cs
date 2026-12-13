using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace DeviceOfHermes.NetCore;

internal class FFI
{
    const string Dll = "dependencies_native/liqtal_ffi.dll";

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate void Log(IntPtr log);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    static extern void SetLogger(Log logger);

    static void OnLog(IntPtr ptr)
    {
        var length = 0;

        while (Marshal.ReadByte(ptr, length) != 0)
        {
            length++;
        }

        var bytes = new byte[length];

        Marshal.Copy(ptr, bytes, 0, length);

        var log = Encoding.UTF8.GetString(bytes);

        Hermes.Say(log);
        Console.WriteLine($"[Dub] {log}");
    }

    static Log logger = OnLog;

    public static void InitLogger()
    {
        SetLogger(logger);
    }

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    static extern int Init(byte[] path, UIntPtr pathLen);

    public static bool Init(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            Hermes.Say("NetCore: Initial path not exists", MessageLevel.Error);

            return false;
        }

        var bytes = Encoding.UTF8.GetBytes(path);
        var len = bytes.Length;

        var res = Init(bytes, new UIntPtr((ulong)len));

        if (res != 0)
        {
            Hermes.Say("NetCore: Initial failed", MessageLevel.Error);

            return false;
        }

        Hermes.Say($"NetCore: Server launched");

        Application.quitting += () => NetCore.FFI.Close();

        return true;
    }

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    static extern void Close();

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    public static extern int PingRequest();

    public static void Ping()
    {
        var watch = new Stopwatch();

        watch.Start();

        var r = NetCore.FFI.PingRequest();

        watch.Stop();

        if (r == 0)
        {
            Hermes.Say($"NetCore Ping: {watch.ElapsedMilliseconds} ms");
        }
        else
        {
            Hermes.Say($"NetCore Ping: failed");
        }
    }
}
