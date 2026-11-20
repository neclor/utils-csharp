using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators;

internal static class NamedTypeSymbolExtensions {
	extension(INamedTypeSymbol type) {
		public ImmutableArray<INamedTypeSymbol> GetTypeChain() {
			List<INamedTypeSymbol> chain = [];
			for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType) {
				chain.Insert(0, current);
			}

			return [.. chain];
		}

		public ImmutableArray<ITypeParameterSymbol> GetFullTypeParameters()
			=> [.. type.GetTypeChain().SelectMany(static t => t.TypeParameters)];
	}
}
