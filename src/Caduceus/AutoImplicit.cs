using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class AutoImplicit
{
    const string ATTR = "DeviceOfHermes.AutoImplicitAttribute";

    public static void RegisteOutput(IncrementalGeneratorInitializationContext context)
    {
        var output = context.SyntaxProvider.ForAttributeWithMetadataName(ATTR, static (node, _) => node is ClassDeclarationSyntax, InitTransform)
            .Unwrap(context);

        context.RegisterSourceOutput(output, GenerateAdditionalSource);
    }

    static bool IsSemiCtor(IMethodSymbol ctor, INamedTypeSymbol ty)
    {
        if (ctor.Parameters.Length != 1 || ctor.DeclaredAccessibility != Accessibility.Public || ctor.IsStatic)
        {
            return false;
        }

        return SymbolEqualityComparer.Default.Equals(ctor.Parameters[0].Type, ty);
    }

    static Result<AutoImplicitInfo?> InitTransform(GeneratorAttributeSyntaxContext ctx, CancellationToken ct)
    {
        var diagnostics = new List<Diagnostic>();
        var cls = (ClassDeclarationSyntax)ctx.TargetNode;
        var symbol = (INamedTypeSymbol)ctx.TargetSymbol;
        var attr = symbol.FindAttribute(ATTR)!;
        var body = (string)attr.Get(0).Value!;
        var args = attr.Get(1).Values;
        var targets = new List<INamedTypeSymbol>();
        var ctors = new List<INamedTypeSymbol>();

        foreach (var target in args)
        {
            var ty = (INamedTypeSymbol)target.Value!;

            if (symbol.Constructors.FirstOrDefault(ctor => IsSemiCtor(ctor, ty)) is null)
            {
                ctors.Add(ty);
            }

            targets.Add(ty);
        }

        if (!cls.Modifiers.Any(mod => mod.IsKind(SyntaxKind.PartialKeyword)))
        {
            diagnostics.Add(Diagnostic.Create(DiagnosticDescriptor.MustBePartial, cls.Identifier.GetLocation(), $"{cls.Identifier.Value}"));

            return new(null, diagnostics.ToImmutableArray());
        }

        return new(new(symbol, body, targets.ToImmutableArray(), ctors.ToImmutableArray()), diagnostics.ToImmutableArray());
    }

    static void GenerateAdditionalSource(SourceProductionContext ctx, AutoImplicitInfo? i)
    {
        var info = i!.Value;

        var impls = info.Targets.Select(target =>
        {
            var selfTy = SyntaxFactory.ParseTypeName(info.Applies.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
            var targetTy = SyntaxFactory.ParseTypeName(target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
            var method = SyntaxFactory.ConversionOperatorDeclaration(SyntaxFactory.Token(SyntaxKind.ImplicitKeyword), selfTy)
                .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PublicKeyword), SyntaxFactory.Token(SyntaxKind.StaticKeyword)))
                .WithParameterList(SyntaxFactory.ParameterList(SyntaxFactory.SingletonSeparatedList(SyntaxFactory.Parameter(SyntaxFactory.Identifier("value")).WithType(targetTy))))
                .WithLeadingTrivia(SyntaxFactory.ParseLeadingTrivia("/// Auto implemented\r\n"))
                .WithBody(SyntaxFactory.Block(SyntaxFactory.ReturnStatement(SyntaxFactory.ObjectCreationExpression(selfTy).WithArgumentList(SyntaxFactory.ArgumentList(SyntaxFactory.SingletonSeparatedList(SyntaxFactory.Argument(SyntaxFactory.IdentifierName("value"))))))));

            return method;
        });

        var ctors = info.Ctor.Select(target =>
        {
            var targetTy = SyntaxFactory.ParseTypeName(target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
            var method = SyntaxFactory.ConstructorDeclaration(info.Applies.Name)
                .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PublicKeyword), SyntaxFactory.Token(SyntaxKind.StaticKeyword)))
                .WithParameterList(SyntaxFactory.ParameterList(SyntaxFactory.SingletonSeparatedList(SyntaxFactory.Parameter(SyntaxFactory.Identifier("value")).WithType(targetTy))))
                .WithLeadingTrivia(SyntaxFactory.ParseLeadingTrivia("/// Auto implemented\r\n"))
                .WithBody(SyntaxFactory.Block(SyntaxFactory.ParseStatement(info.Body)));

            return method;
        });

        var cls = (ClassDeclarationSyntax)info.Applies.DeclaringSyntaxReferences.First().GetSyntax();

        cls = cls.WithAttributeLists(default).WithMembers(default).WithoutTrivia()
            .AddMembers(impls.ToArray())
            .AddMembers(ctors.ToArray());

        var ns = SyntaxFactory.NamespaceDeclaration(SyntaxFactory.ParseName(info.Applies.ContainingNamespace.ToDisplayString()))
            .AddMembers(cls);

        var fileName = $"CADUCEUS_AutoImplicit_{info.Applies.ToDisplayString()}.g.cs";
        var compilation = SyntaxFactory.CompilationUnit().AddMembers(ns)
            .NormalizeWhitespace().ToFullString();

        ctx.AddSource(fileName, compilation);
    }
}

record struct AutoImplicitInfo(INamedTypeSymbol Applies, string Body, ImmutableArray<INamedTypeSymbol> Targets, ImmutableArray<INamedTypeSymbol> Ctor);
