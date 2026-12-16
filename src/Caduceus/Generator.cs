using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

[Generator]
sealed class Generator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        Derive.RegisteOutput(context);
        AutoImplicit.RegisteOutput(context);
    }
}

record struct Result<T>(T Value, ImmutableArray<Diagnostic> Diagnostics);
