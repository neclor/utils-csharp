using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Neclor.Utils.Generators.Collections;
using Neclor.Utils.Generators.Diagnostics;
using Neclor.Utils.Generators.Models;

namespace Neclor.Utils.Generators;

internal abstract class AttributeGenerator<TAttribute, TTargetSyntax> : IIncrementalGenerator
	where TAttribute : Attribute
	where TTargetSyntax : SyntaxNode {
	public void Initialize(IncrementalGeneratorInitializationContext context) {
		IncrementalValueProvider<bool> optionsOk = context.ParseOptionsProvider.Select(static (options, _) => options is CSharpParseOptions { LanguageVersion: >= (LanguageVersion)1500 });

		IncrementalValuesProvider<Result<FileModel>> results = context.SyntaxProvider.ForAttributeWithMetadataName(
				typeof(TAttribute).FullName ?? throw new InvalidOperationException($"{typeof(TAttribute)} has no full name."),
				static (node, _) => node is TTargetSyntax,
				Extract
			)
			.SelectMany(static (results, _) => results);

		context.RegisterSourceOutput(
			results.SelectMany(static (result, _) => result.Diagnostics),
			static (spc, diagnostic) => spc.ReportDiagnostic(diagnostic.ToDiagnostic())
		);

		IncrementalValuesProvider<FileModel> files = results
			.Where(static result => result.Value is not null)
			.Select(static (result, _) => result.Value!);

		context.RegisterSourceOutput(files.Combine(optionsOk), (spc, pair) => AddFile(spc, pair.Left, pair.Right, GetType().Name));
	}

	protected abstract EquatableArray<Result<FileModel>> Extract(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken);

	private static void AddFile(SourceProductionContext spc, FileModel file, bool optionsOk, string generatorName) {
		if (!optionsOk) {
			spc.ReportDiagnostic(Diagnostic.Create(GeneratorDiagnostics.UnsupportedLanguageVersion, Location.None, generatorName));
			return;
		}

		spc.AddSource(file.FileName, file.ToString());
	}
}
