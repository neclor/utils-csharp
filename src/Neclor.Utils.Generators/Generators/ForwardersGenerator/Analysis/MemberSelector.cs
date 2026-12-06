using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators.Forwarders;

internal static class MemberSelector {
	public static List<ISymbol> Select(INamedTypeSymbol interfaceSymbol, CancellationToken cancellationToken) {
		HashSet<string> claimed = new(StringComparer.Ordinal);
		List<ISymbol> properties = [];
		List<ISymbol> indexers = [];
		List<ISymbol> methods = [];

		foreach (INamedTypeSymbol type in (List<INamedTypeSymbol>)[interfaceSymbol, .. interfaceSymbol.AllInterfaces]) {
			foreach (ISymbol member in type.GetMembers()) {
				cancellationToken.ThrowIfCancellationRequested();

				if (member.IsExplicitInterfaceImplementation()) continue;

				string? key = member.GetSignatureKey();
				if (key is null || !claimed.Add(key)) continue;
				if (!CanForward(member)) continue;

				List<ISymbol>? target = member switch {
					IMethodSymbol => methods,
					IPropertySymbol { IsIndexer: true } => indexers,
					IPropertySymbol => properties,
					_ => null
				};

				target?.Add(member);
			}
		}

		return [.. Sort(properties), .. Sort(indexers), .. Sort(methods)];

		static IEnumerable<ISymbol> Sort(IEnumerable<ISymbol> members) => members.OrderBy(static member => member.GetSignatureKey(), StringComparer.Ordinal);
	}

	private static bool CanForward(ISymbol member) =>
		member is { IsStatic: false, IsAbstract: false }
		&& ForwarderAccessibility.ForForwarder(member.DeclaredAccessibility) is not null
		&& member switch {
			IMethodSymbol { MethodKind: MethodKind.Ordinary } => true,
			IPropertySymbol property => ForwarderAccessibility.ForAccessors(property) is not (null, null),
			_ => false
		};
}
