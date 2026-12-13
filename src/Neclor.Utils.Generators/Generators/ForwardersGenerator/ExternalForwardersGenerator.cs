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
		if (attribute.ConstructorArguments.FirstOrDefault().Value is not ITypeSymbol { TypeKind: not TypeKind.Error } type) return null;

		LocationInfo? location = attribute.GetLocationInfo(cancellationToken);

		if (type is not INamedTypeSymbol { TypeKind: TypeKind.Interface } interfaceSymbol) {
			return Result<FileModel>.FromDiagnostic(ForwardersDiagnostics.NotAnInterface, type.ToDisplayString(), location);
		}

		INamedTypeSymbol definition = interfaceSymbol.OriginalDefinition;

		return definition.HasAttribute<GenerateForwardersAttribute>()
			? Result<FileModel>.FromDiagnostic(ForwardersDiagnostics.AlreadyForwarded, definition.ToDisplayString(), location)
			: ForwarderModelFactory.CreateResult(definition, location, assembly, cancellationToken, isExternal: true);
	}
}
