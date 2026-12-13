using Microsoft.CodeAnalysis;
using Neclor.Utils.Generators.Collections;
using Neclor.Utils.Generators.Diagnostics;
using Neclor.Utils.Generators.Models;

namespace Neclor.Utils.Generators.Forwarders;

internal static class ForwarderModelFactory {
	private static readonly AttributeModel _inliningAttribute = new(
		TypeRefModel.Named("System.Runtime.CompilerServices", "MethodImpl"),
		"global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining"
	);

	public static Result<FileModel> CreateResult(INamedTypeSymbol interfaceSymbol, LocationInfo? location, CancellationToken cancellationToken, bool isExternal = false) =>
		Create(interfaceSymbol, isExternal, cancellationToken) is { } file
			? new(file)
			: Result<FileModel>.FromDiagnostic(ForwardersDiagnostics.NothingToForward, interfaceSymbol.ToDisplayString(), location);

	private static FileModel? Create(INamedTypeSymbol interfaceSymbol, bool isExternal, CancellationToken cancellationToken) {
		if (interfaceSymbol.GetTypeChain().Any(static type => type.IsFileLocal)) return null;
		if (ForwarderAccessibility.ForForwarder(interfaceSymbol.GetEffectiveAccessibility()) is not { } classAccessibility) return null;
		if (isExternal) classAccessibility = Accessibility.Internal;

		IReadOnlyList<ISymbol> members = MemberSelector.Select(interfaceSymbol, cancellationToken);
		if (members.Count == 0) return null;

		string receiver = ForwarderNames.ChooseReceiverName(members);
		ExtensionModel extension = new(
			new(interfaceSymbol.ToTypeRefModel(), receiver),
			[.. interfaceSymbol.GetFullTypeParameters().Select(static p => p.ToTypeParameterModel() with { Variance = VarianceKind.None })],
			[.. members.Select(m => CreateMember(m, receiver))]
		);

		TypeModel extensionsClass = new(
			new ClassKindModel(ClassModifier.Static),
			new(ForwarderNames.GetClassName(interfaceSymbol)),
			classAccessibility,
			IsPartial: true,
			Members: [extension],
			Attributes: interfaceSymbol.ToForwardedTypeAttributeModels()
		);

		return new(
			ForwarderNames.GetFileName(interfaceSymbol),
			interfaceSymbol.ContainingNamespace.IsGlobalNamespace ? null : interfaceSymbol.ContainingNamespace.ToDisplayString(),
			Members: [extensionsClass]
		);
	}

	private static MemberModel CreateMember(ISymbol member, string receiver) => member switch {
		IMethodSymbol method => CreateMethod(method, receiver),
		IPropertySymbol { IsIndexer: true } indexer => CreateIndexer(indexer, receiver),
		IPropertySymbol property => CreateProperty(property, receiver),
		_ => throw new InvalidOperationException($"Unsupported member kind: {member.Kind}")
	};

	private static MemberModel CreateMethod(IMethodSymbol method, string receiver) {
		DeclarationNameModel name = method.ToDeclarationNameModel();
		EquatableArray<ParameterModel> parameters = method.Parameters.ToForwardedParameterModels();
		string call = $"{receiver}.{name}({parameters.ToArgumentsText()})";

		return new(
			method.ReturnType.ToTypeRefModel(),
			new MethodKindModel(name, new ExpressionBodyModel(call, method.RefKind != RefKind.None), parameters),
			ForwarderAccessibility.ForMember(method),
			ReturnRefKind: method.RefKind,
			InheritDocFrom: method.GetDocumentationCommentId(),
			Attributes: [
				_inliningAttribute,
				.. method.GetAttributes().ToForwardedAttributeModels(),
				.. method.GetReturnTypeAttributes().ToForwardedAttributeModels(AttributeTarget.Return)
			]
		);
	}

	private static MemberModel CreateProperty(IPropertySymbol property, string receiver) {
		(GetterModel? getter, SetterModel? setter) = CreateAccessors(property, $"{receiver}.{property.Name.ToIdentifier()}");
		return CreatePropertyLike(property, new PropertyKindModel(property.Name, getter, setter));
	}

	private static MemberModel CreateIndexer(IPropertySymbol indexer, string receiver) {
		EquatableArray<ParameterModel> parameters = indexer.Parameters.ToForwardedParameterModels();
		(GetterModel? getter, SetterModel? setter) = CreateAccessors(indexer, $"{receiver}[{parameters.ToArgumentsText()}]");
		return CreatePropertyLike(indexer, new IndexerKindModel(parameters, getter, setter));
	}

	private static (GetterModel? Getter, SetterModel? Setter) CreateAccessors(IPropertySymbol property, string target) {
		Accessibility memberAccessibility = ForwarderAccessibility.ForMember(property);
		(Accessibility? getterAccessibility, Accessibility? setterAccessibility) = ForwarderAccessibility.ForAccessors(property);

		GetterModel? getter = getterAccessibility is { } getterValue && property.GetMethod is { } getMethod
			? new(
				new ExpressionBodyModel(target, property.RefKind != RefKind.None),
				OwnAccessibility(getterValue),
				[
					_inliningAttribute,
					.. getMethod.GetAttributes().ToForwardedAttributeModels(),
					.. getMethod.GetReturnTypeAttributes().ToForwardedAttributeModels(AttributeTarget.Return)
				]
			)
			: null;

		SetterModel? setter = setterAccessibility is { } setterValue && property.SetMethod is { } setMethod
			? new(
				new ExpressionBodyModel($"{target} = value"),
				Accessibility: OwnAccessibility(setterValue),
				Attributes: [
					_inliningAttribute,
					.. setMethod.GetAttributes().ToForwardedAttributeModels(),
					.. setMethod.Parameters.Last().GetAttributes().ToForwardedAttributeModels(AttributeTarget.Param)
				]
			)
			: null;

		return (getter, setter);

		Accessibility OwnAccessibility(Accessibility accessor) => accessor == memberAccessibility
			? Accessibility.NotApplicable
			: accessor;
	}

	private static MemberModel CreatePropertyLike(IPropertySymbol property, MemberKindModel kind) => new(
		property.Type.ToTypeRefModel(),
		kind,
		ForwarderAccessibility.ForMember(property),
		ReturnRefKind: property.RefKind,
		Attributes: property.GetAttributes().ToForwardedAttributeModels(),
		InheritDocFrom: property.GetDocumentationCommentId()
	);
}
