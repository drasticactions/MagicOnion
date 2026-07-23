using System.Collections.Immutable;
using MagicOnion.Client.SourceGenerator;
using MagicOnion.Client.SourceGenerator.CodeAnalysis;
using MagicOnion.Client.SourceGenerator.CodeGen;
using MagicOnion.Client.SourceGenerator.CodeGen.MemoryPack;
using MagicOnion.Client.SourceGenerator.CodeGen.MessagePack;
using MagicOnion.Server.SourceGenerator.CodeGen;
using Microsoft.CodeAnalysis;

namespace MagicOnion.Server.SourceGenerator;

public partial class MagicOnionServerSourceGenerator
{
    static class Emitter
    {
        public static void Emit(GenerationContext context, ImmutableArray<ServiceImplementationRegistration> registrations, ReferenceSymbols referenceSymbols)
        {
            var interfaceSymbols = registrations
                .Select(x => (INamedTypeSymbol)x.ServiceInterfaceSymbol)
                .Distinct(SymbolEqualityComparer.Default)
                .Cast<INamedTypeSymbol>()
                .ToImmutableArray();

            var (serviceCollection, diagnostics) = MethodCollector.Collect(interfaceSymbols, referenceSymbols, context.SourceProductionContext.CancellationToken);

            foreach (var diagnostic in diagnostics)
            {
                context.SourceProductionContext.ReportDiagnostic(diagnostic);
            }

            var servicesByInterfaceFullName = serviceCollection.Services.ToDictionary(x => x.ServiceType.FullName, x => x);
            var hubsByInterfaceFullName = serviceCollection.Hubs.ToDictionary(x => x.ServiceType.FullName, x => x);

            var serviceRegistrations = new List<ServerServiceRegistrationInfo>();
            var hubRegistrations = new List<ServerHubRegistrationInfo>();
            foreach (var registration in registrations.OrderBy(x => x.ImplementationTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), StringComparer.Ordinal))
            {
                var interfaceFullName = MagicOnionTypeInfo.CreateFromSymbol(registration.ServiceInterfaceSymbol).FullName;
                var implementationTypeFullName = registration.ImplementationTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                if (registration.IsStreamingHub)
                {
                    if (hubsByInterfaceFullName.TryGetValue(interfaceFullName, out var hub))
                    {
                        hubRegistrations.Add(new ServerHubRegistrationInfo(implementationTypeFullName, hub));
                    }
                }
                else
                {
                    if (servicesByInterfaceFullName.TryGetValue(interfaceFullName, out var service))
                    {
                        serviceRegistrations.Add(new ServerServiceRegistrationInfo(implementationTypeFullName, service));
                    }
                }
            }

            var generated = EmitCore(context, serviceCollection, serviceRegistrations, hubRegistrations, context.SourceProductionContext.CancellationToken);
            foreach (var (path, source) in generated)
            {
                context.SourceProductionContext.AddSource(context.Options.GenerateFileHintNamePrefix + path, source);
            }
        }

        static IReadOnlyList<(string Path, string Source)> EmitCore(GenerationContext context, MagicOnionServiceCollection serviceCollection, IReadOnlyList<ServerServiceRegistrationInfo> services, IReadOnlyList<ServerHubRegistrationInfo> hubs, CancellationToken cancellationToken)
        {
            var outputs = new List<(string Path, string Source)>();

            // Configure serialization
            (ISerializationFormatterNameMapper Mapper, ISerializerFormatterGenerator Generator, Func<IEnumerable<EnumSerializationInfo>, string> EnumFormatterGenerator)
                serialization = context.Options.Serializer switch
            {
                SerializerType.MemoryPack => (
                    Mapper: new MemoryPackFormatterNameMapper(),
                    Generator: new MemoryPackFormatterRegistrationGenerator(),
                    EnumFormatterGenerator: _ => string.Empty
                ),
                SerializerType.MessagePack => (
                    Mapper: new MessagePackFormatterNameMapper(
                        (context.Options.AdditionalOptions.TryGetValue("MessagePack.FormatterNamespace", out var formatterNamespace) ? formatterNamespace as string : null) ?? "MessagePack.Formatters",
                        context.Options.AdditionalOptions.TryGetValue("MessagePack.GenerateResolverForCustomFormatter", out var generateTypeHintsForCustomFormatter) && generateTypeHintsForCustomFormatter.Equals(true)),
                    Generator: new MessagePackFormatterResolverGenerator(),
                    EnumFormatterGenerator: x => MessagePackEnumFormatterGenerator.Build(context, x)
                ),
                _ => throw new NotImplementedException(),
            };

            cancellationToken.ThrowIfCancellationRequested();

            var serializationInfoCollector = new SerializationInfoCollector(serialization.Mapper);
            var serializationInfoCollection = serializationInfoCollector.Collect(serviceCollection);

            cancellationToken.ThrowIfCancellationRequested();

            var formatterCodeGenContext = new SerializationFormatterCodeGenContext(context.Namespace ?? string.Empty, serializationInfoCollection.RequireRegistrationFormatters, serializationInfoCollection.TypeHints);
            var (serializerHintNameSuffix, serializationSource) = serialization.Generator.Build(context, formatterCodeGenContext);

            cancellationToken.ThrowIfCancellationRequested();

            outputs.Add((GeneratePathFromNamespaceAndTypeName(context.Namespace ?? string.Empty, context.InitializerPartialTypeName), MagicOnionServerInitializerGenerator.Build(context, services, hubs, context.Options.Serializer)));
            outputs.Add((GeneratePathFromNamespaceAndTypeName(context.Namespace ?? string.Empty, context.InitializerPartialTypeName + serializerHintNameSuffix), serializationSource));

            if (serializationInfoCollection.Enums.Any())
            {
                outputs.Add((GeneratePathFromNamespaceAndTypeName(context.Namespace ?? string.Empty, context.InitializerPartialTypeName + ".EnumFormatters"), serialization.EnumFormatterGenerator(serializationInfoCollection.Enums)));
            }

            return outputs.OrderBy(x => x.Path, StringComparer.Ordinal).ToArray();
        }

        static string GeneratePathFromNamespaceAndTypeName(string ns, string className)
        {
            return $"{ns}_{className}".Replace(".", "_").Replace("global::", string.Empty) + ".g.cs";
        }
    }
}
