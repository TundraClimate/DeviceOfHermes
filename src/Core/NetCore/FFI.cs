using System.Diagnostics;
using System.Reflection;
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

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    static extern void FreeStr(IntPtr ptr);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    static extern void FreeStrs(IntPtr ptr, int count);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    static extern int CompileRequest(
        IntPtr sources,
        int sourcesCount,
        IntPtr references,
        int referencesCount,
        out IntPtr assembly,
        out IntPtr diagnostics,
        out int diagnosticsCount
    );

    static IntPtr[] Alloc(string[] data)
    {
        var ptrs = new IntPtr[data.Length];

        for (var i = 0; data.Length > i; i++)
        {
            var bytes = Encoding.UTF8.GetBytes(data[i] + "\0");
            var allocated = Marshal.AllocHGlobal(bytes.Length);

            ptrs[i] = allocated;

            Marshal.Copy(bytes, 0, allocated, bytes.Length);
        }

        return ptrs;
    }

    static void Free(IntPtr[] allocated)
    {
        foreach (var ptr in allocated)
        {
            if (ptr != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(ptr);
            }
        }
    }

    static string[] CurReferences => AppDomain.CurrentDomain.GetAssemblies()
        .Filter(asm => !asm.IsDynamic)
        .Map(asm => asm.Location)
        .Filter(loc => !string.IsNullOrEmpty(loc))
        .ToArray();

    public static Assembly? Compile(string[] sources, out string[] diagnostics)
    {
        if (sources.Length == 0)
        {
            sources = [""];
        }

        IntPtr[] sPtrs = [];
        IntPtr[] rPtrs = [];

        diagnostics = [];

        try
        {
            sPtrs = Alloc(sources);
            rPtrs = Alloc(CurReferences);

            var sgHdl = GCHandle.Alloc(sPtrs, GCHandleType.Pinned);
            var rgHdl = GCHandle.Alloc(rPtrs, GCHandleType.Pinned);

            var assembly = IntPtr.Zero;
            var diags = IntPtr.Zero;
            var diagsCount = 0;

            try
            {
                var res = CompileRequest(sgHdl.AddrOfPinnedObject(), sPtrs.Length, rgHdl.AddrOfPinnedObject(), rPtrs.Length, out assembly, out diags, out diagsCount);

                if (res == 0)
                {
                    var asm = Marshal.PtrToStringUTF8(assembly);
                    var assemblyBytes = Convert.FromBase64String(asm);

                    return Assembly.Load(assemblyBytes);
                }

                var resDiags = new string[diagsCount];

                for (var i = 0; diagsCount > i; i++)
                {
                    var item = Marshal.ReadIntPtr(diags, i * IntPtr.Size);

                    resDiags[i] = Marshal.PtrToStringUTF8(item);
                }

                diagnostics = resDiags;

                return null;
            }
            finally
            {
                sgHdl.Free();
                rgHdl.Free();

                FreeStr(assembly);

                if (diagsCount > 0)
                {
                    FreeStrs(diags, diagsCount);
                }
            }
        }
        finally
        {
            Free(sPtrs);
            Free(rPtrs);
        }
    }
}
