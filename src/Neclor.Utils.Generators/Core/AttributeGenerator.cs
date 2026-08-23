using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neclor.Utils.Generators;

internal abstract class AttributeGenerator<TAttribute, TDeclarationSyntax, TModel> : IIncrementalGenerator
	where TAttribute : Attribute
	where TDeclarationSyntax : MemberDeclarationSyntax
	where TModel : IEquatable<TModel>, IGeneratedSource {
	public void Initialize(IncrementalGeneratorInitializationContext context) {
		IncrementalValueProvider<bool> optionsOk = context.ParseOptionsProvider.Select(CheckParseOptions);

		IncrementalValuesProvider<TModel> sources = context.SyntaxProvider.ForAttributeWithMetadataName(
#pragma warning disable IDE0370
			typeof(TAttribute).FullName!,
#pragma warning restore IDE0370
			static (node, _) => node is TDeclarationSyntax,
			GenerateSource
		);

		context.RegisterSourceOutput(
			sources.Combine(optionsOk),
			(spc, pair) => Execute(spc, pair.Left, pair.Right)
		);
	}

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
			ReportDiagnostics(spc, model);
			if (ShouldGenerate(model)) spc.AddSource(model.Filename, model.Code);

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

	protected abstract TModel GenerateSource(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken);

	protected virtual bool CheckParseOptions(ParseOptions options, CancellationToken cancellationToken) => options is CSharpParseOptions { LanguageVersion: >= (LanguageVersion)1500 };

	protected virtual void ReportDiagnostics(SourceProductionContext spc, TModel model) { }

	protected virtual bool ShouldGenerate(TModel model) => model.Filename.Length > 0 && model.Code.Length > 0;
}
