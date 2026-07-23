using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using MagicOnion.Client.SourceGenerator;
using MagicOnion.Client.SourceGenerator.CodeAnalysis;
using MagicOnion.Server.SourceGenerator.CodeGen;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace MagicOnion.Server.SourceGenerator;

[Generator(LanguageNames.CSharp)]
public partial class MagicOnionServerSourceGenerator : IIncrementalGenerator
{
    public const string MagicOnionServerGenerationAttributeShortName = "MagicOnionServerGeneration";
    public const string MagicOnionServerGenerationAttributeName = $"{MagicOnionServerGenerationAttributeShortName}Attribute";
    public const string MagicOnionServerGenerationAttributeFullName = $"MagicOnion.Server.{MagicOnionServerGenerationAttributeName}";

    public const string MagicOnionServerGenerationOptionAttributeShortName = "MagicOnionServerGenerationOption";
    public const string MagicOnionServerGenerationOptionAttributeName = $"{MagicOnionServerGenerationOptionAttributeShortName}Attribute";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var referenceSymbols = context.CompilationProvider
            .Select(static (x, cancellationToken) => ReferenceSymbols.TryCreate(x, out var rs) ? rs : default)
            .WithTrackingName("mo_ReferenceSymbols");

        var generationAttr = context.SyntaxProvider.ForAttributeWithMetadataName(
            MagicOnionServerGenerationAttributeFullName,
            predicate: static (node, cancellationToken) => node is ClassDeclarationSyntax,
            transform: static (ctx, cancellationToken) => ((ClassDeclarationSyntax)ctx.TargetNode, ctx.Attributes, ctx.SemanticModel));

        context.RegisterSourceOutput(generationAttr.Combine(referenceSymbols), static (sourceProductionContext, value) =>
        {
            var ((initializerClassDecl, attrs, semanticModel), referenceSymbols) = value;
            if (referenceSymbols is null) return;

            var attr = attrs.FirstOrDefault(x => x.AttributeClass?.Name == MagicOnionServerGenerationAttributeName);
            if (attr is null) return;

            var options = ParseServerGenerationOptions(attr, initializerClassDecl, semanticModel);
            if (!TryParseServerGenerationSpec(sourceProductionContext, semanticModel, initializerClassDecl, attr, referenceSymbols, out var spec))
            {
                return;
            }

            var generationContext = new GenerationContext(spec.InitializerPartialTypeNamespace, spec.InitializerPartialTypeName, sourceProductionContext, options);
            Emitter.Emit(generationContext, spec.Registrations, referenceSymbols);
        });
    }

    static GenerationOptions ParseServerGenerationOptions(AttributeData attr, ClassDeclarationSyntax initializerClassDecl, SemanticModel semanticModel)
    {
        var initializerClassSymbol = semanticModel.GetDeclaredSymbol(initializerClassDecl) ?? throw new InvalidOperationException();
        var additionalOptionAttrs = initializerClassSymbol.GetAttributes().Where(x => x.AttributeClass?.Name == MagicOnionServerGenerationOptionAttributeName).ToArray();

        var additionalOptions = new Dictionary<string, object>();
        var options = GenerationOptions.Default with { AdditionalOptions = additionalOptions };

        foreach (var namedArg in attr.NamedArguments)
        {
            if (namedArg.Value.Kind is TypedConstantKind.Error or (not TypedConstantKind.Primitive and not TypedConstantKind.Enum)) continue;

            switch (namedArg.Key)
            {
                case nameof(GenerationOptions.DisableAutoRegistration):
                    options = options with { DisableAutoRegistration = (bool)namedArg.Value.Value! };
                    break;
                case nameof(GenerationOptions.Serializer):
                    options = options with { Serializer = (SerializerType)(int)namedArg.Value.Value! };
                    break;
                case nameof(GenerationOptions.GenerateFileHintNamePrefix):
                    options = options with { GenerateFileHintNamePrefix = (string)namedArg.Value.Value! };
                    break;
            }
        }

        foreach (var additionalOptionAttr in additionalOptionAttrs)
        {
            additionalOptions[additionalOptionAttr.ConstructorArguments[0].Value!.ToString()!] = additionalOptionAttr.ConstructorArguments[1].Value!;
        }

        return options;
    }

    static bool TryParseServerGenerationSpec(SourceProductionContext sourceProductionContext, SemanticModel semanticModel, ClassDeclarationSyntax initializerDeclarationSyntax, AttributeData attr, ReferenceSymbols referenceSymbols, [NotNullWhen(true)] out ServerGenerationSpec? spec)
    {
        if (attr.ConstructorArguments.Length != 0 && attr.ConstructorArguments[0].Kind != TypedConstantKind.Array)
        {
            spec = null;
            return false;
        }

        var scanTargetAssemblies = new List<IAssemblySymbol>();
        if (attr.ConstructorArguments.Length == 0 || attr.ConstructorArguments[0].Values.IsEmpty)
        {
            scanTargetAssemblies.Add(semanticModel.Compilation.Assembly);
        }
        else
        {
            foreach (var typeContainedInTargetAssembly in attr.ConstructorArguments[0].Values) // Type[] typesContainedInTargetAssembly
            {
                if (typeContainedInTargetAssembly.Value is INamedTypeSymbol typeSymbolContainedInTargetAssembly &&
                    typeSymbolContainedInTargetAssembly.ContainingAssembly is { } scanTargetAssembly)
                {
                    scanTargetAssemblies.Add(scanTargetAssembly);
                }
            }
        }

        var classSymbols = new List<INamedTypeSymbol>();
        foreach (var scanTargetAssembly in scanTargetAssemblies)
        {
            Traverse(scanTargetAssembly.GlobalNamespace, classSymbols);
        }

        var registrations = new List<ServiceImplementationRegistration>();
        foreach (var classSymbol in classSymbols)
        {
            if (classSymbol.IsAbstract || classSymbol.TypeParameters.Length > 0) continue;
            if (!classSymbol.AllInterfaces.Any(x => x.ApproximatelyEqual(referenceSymbols.IServiceMarker))) continue;
            if (classSymbol.GetAttributes().Any(x => x.AttributeClass?.Name == "IgnoreAttribute")) continue;
            if (!semanticModel.Compilation.IsSymbolAccessibleWithin(classSymbol, semanticModel.Compilation.Assembly)) continue;

            var serviceInterfaceSymbol = classSymbol.AllInterfaces.FirstOrDefault(x => x.ConstructedFrom.ApproximatelyEqual(referenceSymbols.IService))?.TypeArguments[0] as INamedTypeSymbol;
            if (serviceInterfaceSymbol is null) continue;

            var isStreamingHub = classSymbol.AllInterfaces.Any(x => x.ApproximatelyEqual(referenceSymbols.IStreamingHubMarker));
            registrations.Add(new ServiceImplementationRegistration(classSymbol, serviceInterfaceSymbol, isStreamingHub));
        }

        var initializerClassSymbol = semanticModel.GetDeclaredSymbol(initializerDeclarationSyntax) as INamedTypeSymbol;
        if (initializerClassSymbol is null)
        {
            spec = null;
            return false;
        }

        if (initializerClassSymbol.IsValueType || !initializerDeclarationSyntax.Modifiers.Any(x => x.IsKind(SyntaxKind.PartialKeyword)))
        {
            sourceProductionContext.ReportDiagnostic(Diagnostic.Create(MagicOnionDiagnosticDescriptors.TypeSpecifyingClientGenerationAttributedMustBePartial, initializerClassSymbol.GetLocation()));
            spec = null;
            return false;
        }

        var initializerPartialTypeNamespace = initializerClassSymbol.ContainingNamespace.IsGlobalNamespace
            ? null
            : initializerClassSymbol.ContainingNamespace.ToDisplayString();
        var initializerPartialTypeName = initializerClassSymbol.Name;

        spec = new ServerGenerationSpec(initializerPartialTypeNamespace, initializerPartialTypeName, registrations.ToImmutableArray());
        return true;

        static void Traverse(INamespaceOrTypeSymbol rootNamespaceOrTypeSymbol, List<INamedTypeSymbol> classSymbols)
        {
            foreach (var namespaceOrTypeSymbol in rootNamespaceOrTypeSymbol.GetMembers())
            {
                if (namespaceOrTypeSymbol is INamedTypeSymbol { TypeKind: TypeKind.Class } typeSymbol)
                {
                    classSymbols.Add(typeSymbol);
                    Traverse(typeSymbol, classSymbols); // Nested classes
                }
                else if (namespaceOrTypeSymbol is INamespaceSymbol namespaceSymbol)
                {
                    Traverse(namespaceSymbol, classSymbols);
                }
            }
        }
    }

    internal record ServiceImplementationRegistration(INamedTypeSymbol ImplementationTypeSymbol, INamedTypeSymbol ServiceInterfaceSymbol, bool IsStreamingHub);

    record ServerGenerationSpec(string? InitializerPartialTypeNamespace, string InitializerPartialTypeName, ImmutableArray<ServiceImplementationRegistration> Registrations);
}
