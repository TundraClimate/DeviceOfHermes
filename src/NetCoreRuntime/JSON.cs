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

    public byte[] RequestBody { get; set; } = [];
}

public class Response
{
    public static byte[] ToBytes(Response self)
    {
        return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(self));
    }

    public int Success { get; set; }

    public byte[] Body { get; set; } = [];
}
