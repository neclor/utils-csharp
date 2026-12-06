using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators.Forwarders;

internal static class ForwarderAccessibility {
	public static Accessibility? ForForwarder(Accessibility accessibility) => accessibility switch {
		Accessibility.Public => Accessibility.Public,
		Accessibility.Internal or Accessibility.ProtectedOrInternal => Accessibility.Internal,
		Accessibility.NotApplicable or Accessibility.Private or Accessibility.Protected or Accessibility.ProtectedAndInternal or _ => null
	};

	public static (Accessibility? Get, Accessibility? Set) ForAccessors(IPropertySymbol property) => (
		property.GetMethod is { IsAbstract: false } getter ? ForForwarder(getter.DeclaredAccessibility) : null,
		property.SetMethod is { IsAbstract: false, IsInitOnly: false } setter ? ForForwarder(setter.DeclaredAccessibility) : null
	);

	public static Accessibility ForMember(ISymbol member) => ForForwarder(member.DeclaredAccessibility)!.Value;
}
