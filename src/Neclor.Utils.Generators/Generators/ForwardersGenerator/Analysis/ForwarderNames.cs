using Microsoft.CodeAnalysis;
using Neclor.Utils.Generators.Utils.Symbols;
using Neclor.Utils.Generators.Utils.Text;

namespace Neclor.Utils.Generators;

internal static class ForwarderNames {
	private const string ClassNameSuffix = "ForwardersExtensions";

	public static string GetClassName(INamedTypeSymbol type) => string.Concat(type.GetTypeChain().Select(static t => t.Name)) + ClassNameSuffix;

	public static string GetFileName(INamedTypeSymbol type) {
		string ns = type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString();
		string types = string.Join(".", type.GetTypeChain().Select(static t => $"{t.Name}`{t.Arity}"));
		return $"{ns}.{types}{ClassNameSuffix}.g.cs".SanitizeFileName(".`_");
	}

	public static string ChooseReceiverName(IEnumerable<ISymbol> members) {
		HashSet<string> usedNames = [.. members.SelectMany(static m => m.GetParameters()).Select(static p => p.Name)];

		string name = "instance";
		while (usedNames.Contains(name)) {
			name += "_";
		}

		return name;
	}
}
