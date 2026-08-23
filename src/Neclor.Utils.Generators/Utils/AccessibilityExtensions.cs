using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Neclor.Utils.Generators;

internal static class AccessibilityExtensions {
	extension(Accessibility accessibility) {
		public SyntaxTokenList GetAccessibilityModifiers()
			=> SyntaxFactory.TokenList(
				accessibility switch {
					Accessibility.Private => [SyntaxFactory.Token(SyntaxKind.PrivateKeyword)],
					Accessibility.ProtectedAndInternal => [SyntaxFactory.Token(SyntaxKind.PrivateKeyword), SyntaxFactory.Token(SyntaxKind.ProtectedKeyword)],
					Accessibility.Protected => [SyntaxFactory.Token(SyntaxKind.ProtectedKeyword)],
					Accessibility.Internal => [SyntaxFactory.Token(SyntaxKind.InternalKeyword)],
					Accessibility.ProtectedOrInternal => [SyntaxFactory.Token(SyntaxKind.ProtectedKeyword), SyntaxFactory.Token(SyntaxKind.InternalKeyword)],
					Accessibility.Public => [SyntaxFactory.Token(SyntaxKind.PublicKeyword)],
					Accessibility.NotApplicable or _ => []
				}
			);
	}

	extension(INamedTypeSymbol type) {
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
