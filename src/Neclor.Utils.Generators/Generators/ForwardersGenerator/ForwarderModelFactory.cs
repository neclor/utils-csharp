using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators;

internal static class ForwarderModelFactory {
	public static ForwarderModel? Create(INamedTypeSymbol interfaceSymbol, CancellationToken cancellationToken) {
		if (ForwarderAccessibility.Of(interfaceSymbol.GetEffectiveAccessibility()) is not { } classAccessibility) return null;

		List<ISymbol> members = MemberSelector.Select(interfaceSymbol, cancellationToken);
		if (members.Count == 0) return null;

		return new(
			interfaceSymbol.ContainingNamespace.IsGlobalNamespace ? null : interfaceSymbol.ContainingNamespace.ToDisplayString(),
			classAccessibility,
			ForwarderNames.GetClassName(interfaceSymbol),
			ForwarderNames.GetFileName(interfaceSymbol),
			interfaceSymbol.ToFullName(),
			ForwarderNames.ChooseReceiverName(members),
			CreateTypeParameters(interfaceSymbol.GetFullTypeParameters()),
			members.Select(CreateMember).ToEquatableArray()
		);
	}

	private static MemberModel CreateMember(ISymbol member)
		=> member switch {
			IMethodSymbol method => CreateMethod(method),
			IPropertySymbol { IsIndexer: true } indexer => CreateProperty(indexer, MemberKind.Indexer),
			IPropertySymbol property => CreateProperty(property, MemberKind.Property),
			_ => throw new InvalidOperationException($"Unsupported member kind: {member.Kind}")
		};

	private static MemberModel CreateMethod(IMethodSymbol method)
		=> new(
			MemberKind.Method,
			ForwarderAccessibility.Of(method.DeclaredAccessibility)!,
			method.Name.ToIdentifier(),
			method.RefKind.ToDeclarationPrefix() + method.ReturnType.ToFullName(),
			method.RefKind is RefKind.Ref or RefKind.RefReadOnly,
			CreateTypeParameters(method.TypeParameters),
			CreateParameters(method.Parameters),
			null,
			null
		);

	private static MemberModel CreateProperty(IPropertySymbol property, MemberKind kind) {
		string accessibility = ForwarderAccessibility.Of(property.DeclaredAccessibility)!;
		(string? get, string? set) = ForwarderAccessibility.OfAccessors(property);

		return new(
			kind,
			accessibility,
			property.Name.ToIdentifier(),
			property.Type.ToFullName(),
			false,
			default,
			CreateParameters(property.Parameters),
			GetAccessorModifier(get, accessibility),
			GetAccessorModifier(set, accessibility)
		);
	}

	private static string? GetAccessorModifier(string? accessorAccessibility, string memberAccessibility)
		=> accessorAccessibility is null ? null : accessorAccessibility == memberAccessibility ? "" : accessorAccessibility + " ";

	private static EquatableArray<TypeParameterModel> CreateTypeParameters(IEnumerable<ITypeParameterSymbol> typeParameters)
		=> typeParameters.Select(static tp => new TypeParameterModel(tp.Name.ToIdentifier(), tp.GetConstraintsText())).ToEquatableArray();

	private static EquatableArray<ParameterModel> CreateParameters(IEnumerable<IParameterSymbol> parameters)
		=> parameters.Select(static p => new ParameterModel(p.ToDeclarationText(), p.ToArgumentText())).ToEquatableArray();
}
