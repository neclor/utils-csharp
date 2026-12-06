using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators.Forwarders;

internal static class ForwarderNames {
	private const string ClassNameSuffix = "ForwardersExtensions";

	public static string GetClassName(INamedTypeSymbol type)
		=> string.Join("_", type.GetTypeChain().Select(static t => t.Arity == 0 ? t.Name : $"{t.Name}{t.Arity}")) + ClassNameSuffix;

	public static string GetFileName(INamedTypeSymbol type) {
		string ns = type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString();
		string types = string.Join(".", type.GetTypeChain().Select(static t => $"{t.Name}`{t.Arity}"));
		return $"{ns}.{types}{ClassNameSuffix}.g.cs".SanitizeFileName(".`_");
	}

	public static string ChooseReceiverName(IEnumerable<ISymbol> members) {
		HashSet<string> usedNames = [.. members.SelectMany(static m => m.GetParameters()).Select(static p => p.Name)];

		string name = "instance_";
		while (usedNames.Contains(name)) {
			name += "_";
		}

		return name;
	}
}
