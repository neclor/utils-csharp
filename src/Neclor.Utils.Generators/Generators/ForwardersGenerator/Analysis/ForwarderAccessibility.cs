using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators.Forwarders;

internal static class ForwarderAccessibility {
	public static Accessibility? GetClassAccessibility(INamedTypeSymbol interfaceSymbol, bool isExternal) =>
		interfaceSymbol.GetTypeChain().Any(static type => type.IsFileLocal)
			? null
			: ForForwarder(interfaceSymbol.GetEffectiveAccessibility()) is not { } accessibility
				? null
				: isExternal
					? Accessibility.Internal
					: accessibility;

	public static Accessibility? ForForwarder(Accessibility accessibility) => accessibility switch {
		Accessibility.Public => Accessibility.Public,
		Accessibility.Internal or Accessibility.ProtectedOrInternal => Accessibility.Internal,
		Accessibility.NotApplicable or Accessibility.Private or Accessibility.Protected or Accessibility.ProtectedAndInternal or _ => null
	};

	public static (Accessibility? Get, Accessibility? Set) ForAccessors(IPropertySymbol property, IAssemblySymbol assembly) => (
		property.GetMethod is { } getter && getter.IsAccessibleFrom(assembly) ? ForForwarder(getter.DeclaredAccessibility) : null,
		property.SetMethod is { IsInitOnly: false } setter && setter.IsAccessibleFrom(assembly) ? ForForwarder(setter.DeclaredAccessibility) : null
	);

	public static Accessibility ForMember(ISymbol member) => ForForwarder(member.DeclaredAccessibility)!.Value;
}
