using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators.Diagnostics;

internal static class GeneratorDiagnostics {
	public static readonly DiagnosticDescriptor UnsupportedLanguageVersion = new(
		"NRGEN001",
		"C# 15 is required",
		"{0} generates code that needs C# 15 or later",
		"Usage",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true,
		helpLinkUri: "https://github.com/neclor/utils-csharp"
	);
}
