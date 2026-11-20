using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neclor.Utils.Annotations;

namespace Neclor.Utils.Generators;

[Generator]
internal sealed class ForwardersGenerator : AttributeGenerator<GenerateForwardersAttribute, InterfaceDeclarationSyntax, ForwarderModel> {
	protected override ForwarderModel? Extract(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
		=> context.TargetSymbol is INamedTypeSymbol interfaceSymbol ? ForwarderModelFactory.Create(interfaceSymbol, cancellationToken) : null;

	protected override GeneratedSource Generate(ForwarderModel model) => new(model.FileName, ForwarderWriter.Write(model));
}
