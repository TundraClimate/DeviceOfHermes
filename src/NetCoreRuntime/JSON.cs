using System.Text;
using System.Text.Json;

namespace NetCoreRuntime;

public class Request
{
    public static Request? Parse(byte[] text)
    {
        var json = Encoding.UTF8.GetString(text);

        return JsonSerializer.Deserialize<Request>(json);
    }

    public string RequestType { get; set; } = "";

    public string RequestBody { get; set; } = "";
}

public class Response
{
    public static byte[] ToBytes(Response self)
    {
        return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(self));
    }

    public int Success { get; set; }

    public string Body { get; set; } = "";
}

public class CompileRequest
{
    public static CompileRequest Parse(string text)
    {
        return JsonSerializer.Deserialize<CompileRequest>(text)!;
    }

    public string[] Sources { get; set; } = [];

    public string[] References { get; set; } = [];
}

public class CompileResponse
{
    public static string ToString(CompileResponse self)
    {
        return JsonSerializer.Serialize(self);
    }

    public bool Success { get; set; }

    public byte[] Assembly { get; set; } = [];

    public string[] Diagnostics { get; set; } = [];
}
