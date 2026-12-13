using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neclor.Utils.Annotations;
using Neclor.Utils.Generators.Collections;
using Neclor.Utils.Generators.Diagnostics;
using Neclor.Utils.Generators.Models;

namespace Neclor.Utils.Generators.Forwarders;

[Generator]
internal sealed class ExternalForwardersGenerator : AttributeGenerator<ForwardersForAttribute, CompilationUnitSyntax> {
	protected override EquatableArray<Result<FileModel>> Extract(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken) => [
		.. context.Attributes
			.Select(attribute => CreateResult(attribute, context.SemanticModel.Compilation.Assembly, cancellationToken))
			.OfType<Result<FileModel>>()
	];

	private static Result<FileModel>? CreateResult(AttributeData attribute, IAssemblySymbol assembly, CancellationToken cancellationToken) {
		if (attribute.GetTypeArgument() is not { TypeKind: not TypeKind.Error } type) return null;

		LocationInfo? location = attribute.GetLocationInfo(cancellationToken);

		if (type is not INamedTypeSymbol { TypeKind: TypeKind.Interface } interfaceSymbol) return Result<FileModel>.FromDiagnostic(ForwardersDiagnostics.NotAnInterface, type.ToDisplayString(), location);

		INamedTypeSymbol definition = interfaceSymbol.OriginalDefinition;

		return definition.HasAttribute<GenerateForwardersAttribute>()
			? Result<FileModel>.FromDiagnostic(ForwardersDiagnostics.AlreadyForwarded, definition.ToDisplayString(), location)
			: IsFirstToName(attribute, definition, assembly)
				? ForwarderModelFactory.CreateResult(definition, location, assembly, cancellationToken, true)
				: Result<FileModel>.FromDiagnostic(ForwardersDiagnostics.NamedMoreThanOnce, definition.ToDisplayString(), location);
	}

	private static bool IsFirstToName(AttributeData attribute, INamedTypeSymbol definition, IAssemblySymbol assembly) {
		foreach (AttributeData other in assembly.GetAttributes()) {
			if (
				!other.Is<ForwardersForAttribute>()
				|| other.GetTypeArgument() is not INamedTypeSymbol { TypeKind: TypeKind.Interface } named
				|| !SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, definition)
			) {
				continue;
			}

			return other.IsSameApplicationAs(attribute);
		}

		return true;
	}
}
