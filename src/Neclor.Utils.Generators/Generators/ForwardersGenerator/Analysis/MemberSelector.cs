using Microsoft.CodeAnalysis;
using Neclor.Utils.Annotations;

namespace Neclor.Utils.Generators.Forwarders;

internal static class MemberSelector {
	public static IReadOnlyList<ISymbol> Select(INamedTypeSymbol interfaceSymbol, CancellationToken cancellationToken) {
		List<ISymbol> properties = [];
		List<ISymbol> indexers = [];
		List<ISymbol> methods = [];

		foreach (ISymbol member in interfaceSymbol.GetMembers()) {
			cancellationToken.ThrowIfCancellationRequested();

			if (!CanForward(member)) continue;

			List<ISymbol>? target = member switch {
				IMethodSymbol => methods,
				IPropertySymbol { IsIndexer: true } => indexers,
				IPropertySymbol => properties,
				_ => null
			};

			target?.Add(member);
		}

		return [.. Sort(properties), .. Sort(indexers), .. Sort(methods)];

		static IEnumerable<ISymbol> Sort(IEnumerable<ISymbol> members) =>
			members.OrderBy(static member => member.GetSignatureKey(), StringComparer.Ordinal);
	}

	private static bool CanForward(ISymbol member) =>
		member is { IsStatic: false }
		&& !member.IsExplicitInterfaceImplementation()
		&& !member.HasAttribute<NoForwardAttribute>()
		&& ForwarderAccessibility.ForForwarder(member.DeclaredAccessibility) is not null
		&& member switch {
			IMethodSymbol { MethodKind: MethodKind.Ordinary } => true,
			IPropertySymbol property => ForwarderAccessibility.ForAccessors(property) is not (null, null),
			_ => false
		};
}
