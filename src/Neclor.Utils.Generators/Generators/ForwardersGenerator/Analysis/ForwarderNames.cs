using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators.Forwarders;

internal static class ForwarderNames {
	private const string ClassNameSuffix = "ForwardersExtensions";

	public static string GetClassName(INamedTypeSymbol type, string? externalAssemblyName = null) =>
		string.Join("_", type.GetTypeChain().Select(static t => $"{t.Name}_{t.Arity}"))
		+ ClassNameSuffix
		+ (externalAssemblyName is null ? "" : "_" + externalAssemblyName.SanitizeFileName("_"));

	public static string GetFileName(INamedTypeSymbol type) {
		string ns = type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString();
		string types = string.Join(".", type.GetTypeChain().Select(static t => $"{t.Name}`{t.Arity}"));
		return $"{ns}.{types}{ClassNameSuffix}.g.cs".SanitizeFileName(".`_");
	}

	public static string ChooseReceiverName(INamedTypeSymbol interfaceSymbol, IEnumerable<ISymbol> members) {
		List<ISymbol> memberList = [.. members];
		HashSet<string> usedNames = [
			.. memberList.SelectMany(static m => m.GetParameters()).Select(static p => p.Name),
			.. memberList.OfType<IMethodSymbol>().SelectMany(static m => m.TypeParameters).Select(static p => p.Name),
			.. interfaceSymbol.GetFullTypeParameters().Select(static p => p.Name)
		];

		string name = "instance_";
		while (usedNames.Contains(name)) {
			name += "_";
		}

		return name;
	}
}
