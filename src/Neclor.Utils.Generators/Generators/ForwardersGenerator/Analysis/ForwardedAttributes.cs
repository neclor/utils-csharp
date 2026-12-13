using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Neclor.Utils.Generators.Collections;
using Neclor.Utils.Generators.Models;

namespace Neclor.Utils.Generators.Forwarders;

internal static class ForwardedAttributes {
	private static readonly HashSet<string> _forwardableAttributeNames = [
		"System.Diagnostics.CodeAnalysis.AllowNullAttribute",
		"System.Diagnostics.CodeAnalysis.DisallowNullAttribute",
		"System.Diagnostics.CodeAnalysis.MaybeNullAttribute",
		"System.Diagnostics.CodeAnalysis.NotNullAttribute",
		"System.Diagnostics.CodeAnalysis.MaybeNullWhenAttribute",
		"System.Diagnostics.CodeAnalysis.NotNullWhenAttribute",
		"System.Diagnostics.CodeAnalysis.NotNullIfNotNullAttribute",

		"System.Runtime.CompilerServices.CallerMemberNameAttribute",
		"System.Runtime.CompilerServices.CallerFilePathAttribute",
		"System.Runtime.CompilerServices.CallerLineNumberAttribute",
		"System.Runtime.CompilerServices.CallerArgumentExpressionAttribute",

		"System.Runtime.CompilerServices.EnumeratorCancellationAttribute",
		"System.Runtime.CompilerServices.OverloadResolutionPriorityAttribute",
		"System.Runtime.CompilerServices.InterpolatedStringHandlerArgumentAttribute",

		"System.Diagnostics.CodeAnalysis.DoesNotReturnAttribute",
		"System.Diagnostics.CodeAnalysis.DoesNotReturnIfAttribute",
		"System.Diagnostics.CodeAnalysis.UnscopedRefAttribute",
		"System.Diagnostics.CodeAnalysis.StringSyntaxAttribute",
		"System.Diagnostics.CodeAnalysis.ConstantExpectedAttribute",

		"System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembersAttribute",
		"System.Diagnostics.CodeAnalysis.RequiresUnreferencedCodeAttribute",
		"System.Diagnostics.CodeAnalysis.RequiresDynamicCodeAttribute",
		"System.Diagnostics.CodeAnalysis.RequiresAssemblyFilesAttribute",

		"System.ObsoleteAttribute",
		"System.Diagnostics.CodeAnalysis.ExperimentalAttribute"
	];

	private static readonly HashSet<string> _forwardableTypeAttributeNames = [
		"System.ObsoleteAttribute",
		"System.Diagnostics.CodeAnalysis.ExperimentalAttribute"
	];

	private static readonly AttributeModel _optionalAttribute = new(TypeRefModel.Named("System.Runtime.InteropServices", "Optional"));

	extension(INamedTypeSymbol type) {
		public EquatableArray<AttributeModel> ToForwardedTypeAttributeModels() => [
			.. type.GetTypeChain()
				.Reverse()
				.SelectMany(static t => t.GetAttributes())
				.Where(static attribute => attribute.AttributeClass is { } attributeType && _forwardableTypeAttributeNames.Contains(attributeType.ToDisplayString()))
				.GroupBy(static attribute => attribute.AttributeClass!.ToDisplayString())
				.Select(static group => ToForwardedAttributeModel(group.First(), AttributeTarget.None))
				.OfType<AttributeModel>()
		];
	}

	extension(IParameterSymbol parameter) {
		public ParameterModel ToForwardedParameterModel() => parameter.ToParameterModel() with {
			Attributes = parameter is { IsOptional: true, HasExplicitDefaultValue: false }
				? [_optionalAttribute, .. parameter.GetAttributes().ToForwardedAttributeModels()]
				: parameter.GetAttributes().ToForwardedAttributeModels()
		};
	}

	extension(ImmutableArray<IParameterSymbol> parameters) {
		public EquatableArray<ParameterModel> ToForwardedParameterModels() => [
			.. parameters.Select(static p => p.ToForwardedParameterModel())
		];
	}

	extension(ImmutableArray<AttributeData> attributes) {
		public EquatableArray<AttributeModel> ToForwardedAttributeModels(AttributeTarget target = AttributeTarget.None) => [
			.. attributes.Select(attribute => ToForwardedAttributeModel(attribute, target)).OfType<AttributeModel>()
		];
	}

	private static AttributeModel? ToForwardedAttributeModel(AttributeData attribute, AttributeTarget target) {
		if (attribute.AttributeClass is not { } type || !_forwardableAttributeNames.Contains(type.ToDisplayString())) return null;

		List<string> arguments = [];
		foreach (TypedConstant argument in attribute.ConstructorArguments) {
			if (ToText(argument) is not { } text) return null;

			arguments.Add(text);
		}

		foreach (KeyValuePair<string, TypedConstant> named in attribute.NamedArguments) {
			if (ToText(named.Value) is not { } text) return null;

			arguments.Add($"{named.Key} = {text}");
		}

		return new(type.ToTypeRefModel(), [.. arguments], target);
	}

	private static string? ToText(TypedConstant argument) => argument switch {
		{ Kind: not TypedConstantKind.Error, IsNull: true } => "null",
		{ Kind: TypedConstantKind.Primitive, Value: { } value } => SymbolDisplay.FormatPrimitive(value, true, false),
		{ Kind: TypedConstantKind.Enum, Type: { } type, Value: { } value } => $"({type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})({SymbolDisplay.FormatPrimitive(value, false, false)})",
		{ Kind: TypedConstantKind.Type, Value: ITypeSymbol type } => $"typeof({type.ToFullName()})",
		{ Kind: TypedConstantKind.Array, Type: IArrayTypeSymbol array } => ToArrayText(array, argument.Values),
		_ => null // Only a constant with an error in it: the compiler reports that itself.
	};

	private static string? ToArrayText(IArrayTypeSymbol array, ImmutableArray<TypedConstant> items) {
		List<string> texts = [];
		foreach (TypedConstant item in items) {
			if (ToText(item) is not { } text) return null;

			texts.Add(text);
		}

		return $"new {array.ElementType.ToFullName()}[] {{ {string.Join(", ", texts)} }}";
	}
}
