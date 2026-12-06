using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neclor.Utils.Annotations;
using Neclor.Utils.Generators.Models;

namespace Neclor.Utils.Generators.Forwarders;

[Generator]
internal sealed class ForwardersGenerator : AttributeGenerator<GenerateForwardersAttribute, InterfaceDeclarationSyntax, FileModel> {
	protected override FileModel? Extract(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken) =>
		context.TargetSymbol is INamedTypeSymbol interfaceSymbol ? ForwarderModelFactory.Create(interfaceSymbol, cancellationToken) : null;

	protected override GeneratedSource Generate(FileModel model) => new(model.FileName, model.ToString());
}
