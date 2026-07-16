using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neclor.Utils.Generators;

public abstract class AttributeGenerator<TAttribute, TDeclarationSyntax, TModel> : IIncrementalGenerator
	where TAttribute : Attribute
	where TDeclarationSyntax : MemberDeclarationSyntax
	where TModel : IEquatable<TModel> {
	public void Initialize(IncrementalGeneratorInitializationContext context) {
		IncrementalValueProvider<bool> optionsOk = context.ParseOptionsProvider.Select(CheckParseOptions);

		IncrementalValuesProvider<TModel> models = context.SyntaxProvider.ForAttributeWithMetadataName(
#pragma warning disable IDE0370
			typeof(TAttribute).FullName!,
#pragma warning restore IDE0370
			static (node, _) => node is TDeclarationSyntax,
			CreateModel
		);

		context.RegisterSourceOutput(
			models.Combine(optionsOk),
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
			(string filename, string code) = GenerateCode(model);
			spc.AddSource(filename, code);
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

	protected virtual bool CheckParseOptions(ParseOptions options, CancellationToken cancellationToken)
		=> options is CSharpParseOptions { LanguageVersion: >= (LanguageVersion)1400 };

	protected abstract TModel CreateModel(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken);

	protected abstract (string Filename, string Code) GenerateCode(TModel model);
}
