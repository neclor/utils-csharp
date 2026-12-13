using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Neclor.Utils.Generators.Collections;

namespace Neclor.Utils.Generators;

internal abstract class AttributeGenerator<TAttribute, TTargetSyntax, TModel> : IIncrementalGenerator
	where TAttribute : Attribute
	where TTargetSyntax : SyntaxNode
	where TModel : class, IEquatable<TModel> {
	public void Initialize(IncrementalGeneratorInitializationContext context) {
		IncrementalValueProvider<bool> optionsOk = context.ParseOptionsProvider.Select(CheckParseOptions);

		IncrementalValuesProvider<TModel> models = context.SyntaxProvider.ForAttributeWithMetadataName(
				typeof(TAttribute).FullName ?? throw new InvalidOperationException($"{typeof(TAttribute)} has no full name."),
				static (node, _) => node is TTargetSyntax,
				Extract
			)
			.SelectMany(static (models, _) => models);

		context.RegisterSourceOutput(
			models.Combine(optionsOk),
			(spc, pair) => Execute(spc, pair.Left, pair.Right)
		);
	}

	protected abstract EquatableArray<TModel> Extract(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken);

	protected abstract GeneratedSource Generate(TModel model);

	protected virtual bool CheckParseOptions(ParseOptions options, CancellationToken cancellationToken) => options is CSharpParseOptions { LanguageVersion: >= (LanguageVersion)1500 };

	private void Execute(SourceProductionContext spc, TModel model, bool optionsOk) {
		if (!optionsOk) {
			spc.ReportDiagnostic(
				Diagnostic.Create(
					new("GEN001", "Parse options error", $"{GetType().Name}", "Usage", DiagnosticSeverity.Error, true),
					Location.None
				)
			);

			return;
		}

		try {
			GeneratedSource source = Generate(model);
			spc.AddSource(source.HintName, source.Code);

#pragma warning disable CA1031
		} catch (Exception e) {
#pragma warning restore CA1031
			spc.ReportDiagnostic(
				Diagnostic.Create(
					new("GEN002", "Generator error", $"{GetType().Name} failed: {e.Message}", "Usage", DiagnosticSeverity.Error, true),
					Location.None
				)
			);
		}
	}
}
