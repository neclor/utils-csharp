using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Neclor.Utils.Generators;

internal static class ForwarderAccessibility {
	// The accessibility of a forwarder, or null if the symbol cannot be forwarded.
	public static Accessibility? GetForwarderAccessibility(Accessibility accessibility) => accessibility switch {
		Accessibility.Public => Accessibility.Public,
		Accessibility.Internal or Accessibility.ProtectedOrInternal => Accessibility.Internal,
		Accessibility.NotApplicable or Accessibility.Private or Accessibility.Protected or Accessibility.ProtectedAndInternal => null,
		_ => null
	};

	public static string? GetForwarderKeyword(Accessibility accessibility)
		=> GetForwarderAccessibility(accessibility) is { } result ? SyntaxFacts.GetText(result) : null;

	public static (string? Get, string? Set) GetAccessorKeywords(IPropertySymbol property) => (
		property.GetMethod is { IsAbstract: false } getter ? GetForwarderKeyword(getter.DeclaredAccessibility) : null,
		property.SetMethod is { IsAbstract: false, IsInitOnly: false } setter ? GetForwarderKeyword(setter.DeclaredAccessibility) : null
	);
}
