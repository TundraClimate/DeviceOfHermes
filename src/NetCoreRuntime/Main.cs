using System.Buffers.Binary;

namespace NetCoreRuntime;

static class NetCoreRuntime
{
    static async Task Main()
    {
        var stdin = Console.OpenStandardInput();
        var stdout = Console.OpenStandardOutput();

        while (await ReceiveData(stdin) is byte[] data)
        {
            var req = Request.Parse(data);

            byte[] outdata = req!.RequestType switch
            {
                "Ping" => Response.ToBytes(new Response { Success = 0, Body = "Pong" }),
                "Compile" => Response.ToBytes(new Response { Success = 0, Body = CompileResponse.ToString(Compiler.Compile(CompileRequest.Parse(req.RequestBody))) }),

                _ => Response.ToBytes(new Response { Success = -3, Body = "" }),
            };

            await FlushData(stdout, outdata);
        }
    }

    static async Task<byte[]?> ReceiveData(Stream stdin)
    {
        var header = new byte[4];

        var offset = 0;

        while (offset < 4)
        {
            var read = await stdin.ReadAsync(header.AsMemory(offset, 4 - offset));

            if (read == 0)
            {
                return null;
            }

            offset += read;
        }

        var length = BinaryPrimitives.ReadInt32LittleEndian(header);

        if (length is < 0 or > 64 * 1024 * 1024)
        {
            return null;
        }

        var data = new byte[length];

        offset = 0;

        while (offset < length)
        {
            var read = await stdin.ReadAsync(data.AsMemory(offset, length - offset));

            if (read == 0)
            {
                return null;
            }

            offset += read;
        }

        return data;
    }

    static async Task FlushData(Stream stdout, byte[] data)
    {
        var length = data.Length;
        var header = new byte[4];

        BinaryPrimitives.WriteInt32LittleEndian(header, length);

        await stdout.WriteAsync(header);
        await stdout.WriteAsync(data);
        await stdout.FlushAsync();
    }
}
