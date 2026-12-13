using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neclor.Utils.Annotations;
using Neclor.Utils.Generators.Collections;
using Neclor.Utils.Generators.Models;

namespace Neclor.Utils.Generators.Forwarders;

[Generator]
internal sealed class ExternalForwardersGenerator : AttributeGenerator<GenerateForwardersAttribute, CompilationUnitSyntax, FileModel> {
	protected override EquatableArray<FileModel> Extract(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken) => [
		.. context.Attributes
			.Select(static attribute => attribute.ConstructorArguments.FirstOrDefault().Value)
			.OfType<INamedTypeSymbol>()
			.Where(static type => type.TypeKind == TypeKind.Interface)
			.Select(static type => type.OriginalDefinition)
			.Select(type => ForwarderModelFactory.Create(type, cancellationToken))
			.OfType<FileModel>()
	];

	protected override GeneratedSource Generate(FileModel model) => new(model.FileName, model.ToString());
}
