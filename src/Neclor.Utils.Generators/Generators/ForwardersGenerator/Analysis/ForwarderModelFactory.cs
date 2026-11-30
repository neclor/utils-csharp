using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Neclor.Utils.Generators.Utils.Collections;
using Neclor.Utils.Generators.Utils.Symbols;

namespace Neclor.Utils.Generators;

internal static class ForwarderModelFactory {
	public static FileModel? Create(INamedTypeSymbol interfaceSymbol, CancellationToken cancellationToken) {
		if (ForwarderAccessibility.GetForwarderAccessibility(interfaceSymbol.GetEffectiveAccessibility()) is not { } classAccessibility) return null;

		List<ISymbol> members = MemberSelector.Select(interfaceSymbol, cancellationToken);
		if (members.Count == 0) return null;

		string receiver = ForwarderNames.ChooseReceiverName(members);
		ExtensionModel extension = new(
			TypeParameters: CreateTypeParameterList(interfaceSymbol.GetFullTypeParameters()),
			ReceiverType: interfaceSymbol.ToFullName(),
			ReceiverName: receiver,
			Constraints: string.Concat(interfaceSymbol.GetTypeChain().Select(static t => t.ToConstraintsText())),
			Members: members.Select(m => CreateMember(m, receiver)).ToEquatableArray()
		);

		ClassModel extensionsClass = new(
			Accessibility: classAccessibility,
			IsPartial: true,
			Name: ForwarderNames.GetClassName(interfaceSymbol),
			Members: new([extension]),
			Kind: ClassKind.StaticClass
		);

		return new(
			FileName: ForwarderNames.GetFileName(interfaceSymbol),
			Namespace: interfaceSymbol.ContainingNamespace.IsGlobalNamespace ? null : interfaceSymbol.ContainingNamespace.ToDisplayString(),
			Usings: new(["System.Runtime.CompilerServices"]),
			Members: new([extensionsClass])
		);
	}

	private static ICodeModel CreateMember(ISymbol member, string receiver)
		=> member switch {
			IMethodSymbol method => CreateMethod(method, receiver),
			IPropertySymbol { IsIndexer: true } indexer => CreateIndexer(indexer, receiver),
			IPropertySymbol property => CreateProperty(property, receiver),
			_ => throw new InvalidOperationException($"Unsupported member kind: {member.Kind}")
		};

	private static MethodModel CreateMethod(IMethodSymbol method, string receiver)
		=> new(
			ForwarderAccessibility.GetForwarderKeyword(method.DeclaredAccessibility)!,
			method.ToDisplayString(SymbolFormats.Signature),
			method.ToDisplayString(SymbolFormats.Name),
			method.ReturnsByRef || method.ReturnsByRefReadonly,
			method.ToConstraintsText(),
			CreateParameters(method.Parameters),
			receiver
		);

	private static PropertyModel CreateProperty(IPropertySymbol property, string receiver) {
		(string accessibility, string? getter, string? setter) = GetAccessibility(property);

		return new(
			accessibility,
			property.ToDisplayString(SymbolFormats.Signature),
			property.ToDisplayString(SymbolFormats.Name),
			getter,
			setter,
			receiver
		);
	}

	private static IndexerModel CreateIndexer(IPropertySymbol indexer, string receiver) {
		(string accessibility, string? getter, string? setter) = GetAccessibility(indexer);

		return new(
			accessibility,
			indexer.ToDisplayString(SymbolFormats.Signature),
			CreateParameters(indexer.Parameters),
			getter,
			setter,
			receiver
		);
	}

	// The accessibility of a property or an indexer and the modifiers of its accessors.
	private static (string Accessibility, string? GetterModifier, string? SetterModifier) GetAccessibility(IPropertySymbol property) {
		string accessibility = ForwarderAccessibility.GetForwarderKeyword(property.DeclaredAccessibility)!;
		(string? get, string? set) = ForwarderAccessibility.GetAccessorKeywords(property);

		return (accessibility, GetAccessorModifier(get, accessibility), GetAccessorModifier(set, accessibility));
	}

	private static string? GetAccessorModifier(string? accessorAccessibility, string memberAccessibility)
		=> accessorAccessibility is null ? null : accessorAccessibility == memberAccessibility ? "" : accessorAccessibility + " ";

	private static string CreateTypeParameterList(ImmutableArray<ITypeParameterSymbol> typeParameters)
		=> typeParameters.IsEmpty ? "" : $"<{string.Join(", ", typeParameters.Select(static tp => tp.ToDisplayString(SymbolFormats.Name)))}>";

	private static EquatableArray<ParameterModel> CreateParameters(IEnumerable<IParameterSymbol> parameters)
		=> parameters.Select(static p => new ParameterModel(p.ToDeclarationText(), p.ToArgumentText())).ToEquatableArray();
}
