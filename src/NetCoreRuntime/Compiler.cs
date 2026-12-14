using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace NetCoreRuntime;

public static class Compiler
{
    public static CompileResponse Compile(CompileRequest request)
    {
        var syntaxes = request.Sources.Select(source => CSharpSyntaxTree.ParseText(source));
        var references = request.References.Select(p => MetadataReference.CreateFromFile(p)).ToArray();

        var compilation = CSharpCompilation.Create(
            $"dyn_{Guid.NewGuid():N}",
            syntaxes,
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        );

        using var stream = new MemoryStream();

        var res = compilation.Emit(stream);

        return new CompileResponse()
        {
            Success = res.Success,
            Assembly = stream.ToArray(),
            Diagnostics = res.Diagnostics.Select(d => d.ToString()).ToArray()
        };
    }
}
