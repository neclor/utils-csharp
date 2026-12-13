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

	public static Result<FileModel> CreateResult(INamedTypeSymbol interfaceSymbol, LocationInfo? location, IAssemblySymbol assembly, CancellationToken cancellationToken, bool isExternal = false) {
		if (ForwarderAccessibility.GetClassAccessibility(interfaceSymbol, isExternal) is not { } classAccessibility) return NothingToForward(interfaceSymbol, location);

		(IReadOnlyList<ISymbol> forwardable, IReadOnlyList<ISymbol> unforwardable) = MemberSelector.Select(interfaceSymbol, assembly, cancellationToken);
		if (forwardable.Count == 0) return NothingToForward(interfaceSymbol, location);

		FileModel file = CreateFile(interfaceSymbol, forwardable, classAccessibility, assembly, isExternal);

		return unforwardable.Count == 0
			? new(file)
			: new(file, [new(ForwardersDiagnostics.MembersSkipped, string.Join(", ", unforwardable.Select(static m => m.ToDisplayString())), location)]);
	}

	private static Result<FileModel> NothingToForward(INamedTypeSymbol interfaceSymbol, LocationInfo? location) =>
		Result<FileModel>.FromDiagnostic(ForwardersDiagnostics.NothingToForward, interfaceSymbol.ToDisplayString(), location);

	private static FileModel CreateFile(INamedTypeSymbol interfaceSymbol, IReadOnlyList<ISymbol> members, Accessibility classAccessibility, IAssemblySymbol assembly, bool isExternal) {
		string receiver = ForwarderNames.ChooseReceiverName(interfaceSymbol, members);
		ExtensionModel extension = new(
			new(interfaceSymbol.ToTypeRefModel(), receiver),
			[.. interfaceSymbol.GetFullTypeParameters().Select(static p => p.ToTypeParameterModel() with { Variance = VarianceKind.None })],
			[.. members.Select(m => CreateMember(m, receiver, assembly))]
		);

		TypeModel extensionsClass = new(
			new ClassKindModel(ClassModifier.Static),
			new(ForwarderNames.GetClassName(interfaceSymbol, isExternal ? assembly.Name : null)),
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

	private static MemberModel CreateMember(ISymbol member, string receiver, IAssemblySymbol assembly) => member switch {
		IMethodSymbol method => CreateMethod(method, receiver),
		IPropertySymbol { IsIndexer: true } indexer => CreateIndexer(indexer, receiver, assembly),
		IPropertySymbol property => CreateProperty(property, receiver, assembly),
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
			Attributes: [_inliningAttribute, .. method.GetAttributes().ToForwardedAttributeModels(), .. method.GetReturnTypeAttributes().ToForwardedAttributeModels(AttributeTarget.Return)]
		);
	}

	private static MemberModel CreateProperty(IPropertySymbol property, string receiver, IAssemblySymbol assembly) {
		(GetterModel? getter, SetterModel? setter) = CreateAccessors(property, $"{receiver}.{property.Name.ToIdentifier()}", assembly);
		return CreatePropertyLike(property, new PropertyKindModel(property.Name, getter, setter));
	}

	private static MemberModel CreateIndexer(IPropertySymbol indexer, string receiver, IAssemblySymbol assembly) {
		EquatableArray<ParameterModel> parameters = indexer.Parameters.ToForwardedParameterModels();
		(GetterModel? getter, SetterModel? setter) = CreateAccessors(indexer, $"{receiver}[{parameters.ToArgumentsText()}]", assembly);
		return CreatePropertyLike(indexer, new IndexerKindModel(parameters, getter, setter));
	}

	private static (GetterModel? Getter, SetterModel? Setter) CreateAccessors(IPropertySymbol property, string target, IAssemblySymbol assembly) {
		Accessibility memberAccessibility = ForwarderAccessibility.ForMember(property);
		(Accessibility? getterAccessibility, Accessibility? setterAccessibility) = ForwarderAccessibility.ForAccessors(property, assembly);

		GetterModel? getter = getterAccessibility is { } getterValue && property.GetMethod is { } getMethod
			? new(
				new ExpressionBodyModel(target, property.RefKind != RefKind.None),
				OwnAccessibility(getterValue),
				[_inliningAttribute, .. getMethod.GetAttributes().ToForwardedAttributeModels(), .. getMethod.GetReturnTypeAttributes().ToForwardedAttributeModels(AttributeTarget.Return)]
			)
			: null;

		SetterModel? setter = setterAccessibility is { } setterValue && property.SetMethod is { } setMethod
			? new(
				new ExpressionBodyModel($"{target} = value"),
				Accessibility: OwnAccessibility(setterValue),
				Attributes: [_inliningAttribute, .. setMethod.GetAttributes().ToForwardedAttributeModels(), .. setMethod.Parameters.Last().GetAttributes().ToForwardedAttributeModels(AttributeTarget.Param)]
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
