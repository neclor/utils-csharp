using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators;

internal static class ForwarderAccessibility {
	public static string? Of(Accessibility accessibility)
		=> accessibility switch {
			Accessibility.Public => "public",
			Accessibility.Internal or Accessibility.ProtectedOrInternal => "internal",
			_ => null
		};

	public static (string? Get, string? Set) OfAccessors(IPropertySymbol property)
		=> (
			property.GetMethod is { IsAbstract: false } getter ? Of(getter.DeclaredAccessibility) : null,
			property.SetMethod is { IsAbstract: false, IsInitOnly: false } setter ? Of(setter.DeclaredAccessibility) : null
		);
}
