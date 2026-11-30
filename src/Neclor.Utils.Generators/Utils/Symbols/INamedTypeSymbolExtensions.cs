using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators.Utils.Symbols;

internal static class INamedTypeSymbolExtensions {
	extension(INamedTypeSymbol type) {
		public ImmutableArray<INamedTypeSymbol> GetTypeChain() {
			List<INamedTypeSymbol> chain = [];
			for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType) {
				chain.Insert(0, current);
			}

			return [.. chain];
		}

		public ImmutableArray<ITypeParameterSymbol> GetFullTypeParameters() => [.. type.GetTypeChain().SelectMany(static t => t.TypeParameters)];

		public Accessibility GetEffectiveAccessibility() {
			bool sawPrivate = false;
			bool sawProtected = false;
			bool sawInternal = false;
			bool sawProtectedOrInternal = false;

			for (INamedTypeSymbol? t = type; t is not null; t = t.ContainingType) {
				switch (t.DeclaredAccessibility) {
					case Accessibility.Private: sawPrivate = true; break;

					case Accessibility.ProtectedAndInternal: {
						sawProtected = true;
						sawInternal = true;
						break;
					}

					case Accessibility.Protected: sawProtected = true; break;
					case Accessibility.Internal: sawInternal = true; break;
					case Accessibility.ProtectedOrInternal: sawProtectedOrInternal = true; break;

					case Accessibility.Public:
					case Accessibility.NotApplicable:
					default:
						break;
				}
			}

			return sawPrivate
				? Accessibility.Private
				: (sawProtected, sawInternal, sawProtectedOrInternal) switch {
					(true, true, _) => Accessibility.ProtectedAndInternal,
					(true, false, _) => Accessibility.Protected,
					(false, true, _) => Accessibility.Internal,
					(_, _, true) => Accessibility.ProtectedOrInternal,
					_ => Accessibility.Public
				};
		}
	}
}
