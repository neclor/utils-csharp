using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neclor.Utils.Annotations;
using Neclor.Utils.Generators.Collections;
using Neclor.Utils.Generators.Models;

namespace Neclor.Utils.Generators.Forwarders;

[Generator]
internal sealed class ForwardersGenerator : AttributeGenerator<GenerateForwardersAttribute, InterfaceDeclarationSyntax> {
	protected override EquatableArray<Result<FileModel>> Extract(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken) =>
		context.TargetSymbol is INamedTypeSymbol interfaceSymbol && IsFirstApplication(interfaceSymbol, context.Attributes[0])
			? [ForwarderModelFactory.CreateResult(interfaceSymbol, context.Attributes[0].GetLocationInfo(cancellationToken), context.SemanticModel.Compilation.Assembly, cancellationToken)]
			: [];

	private static bool IsFirstApplication(INamedTypeSymbol interfaceSymbol, AttributeData attribute) =>
		interfaceSymbol.GetAttributes()
			.FirstOrDefault(static a => a.Is<GenerateForwardersAttribute>()) is not { } first
		|| first.IsSameApplicationAs(attribute);
}
