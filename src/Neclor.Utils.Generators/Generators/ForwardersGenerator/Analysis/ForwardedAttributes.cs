using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Neclor.Utils.Generators.Collections;
using Neclor.Utils.Generators.Models;

namespace Neclor.Utils.Generators.Forwarders;

internal static class ForwardedAttributes {
	private static readonly HashSet<string> _names = [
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
		"System.ObsoleteAttribute"
	];

	extension(IParameterSymbol parameter) {
		public ParameterModel ToForwardedParameterModel() =>
			parameter.ToParameterModel() with { Attributes = parameter.GetAttributes().ToForwardedAttributeModels() };
	}

	extension(ImmutableArray<IParameterSymbol> parameters) {
		public EquatableArray<ParameterModel> ToForwardedParameterModels() => [
			.. parameters.Select(static p => p.ToForwardedParameterModel())
		];
	}

	extension(ImmutableArray<AttributeData> attributes) {
		public EquatableArray<AttributeModel> ToForwardedAttributeModels(AttributeTarget target = AttributeTarget.None) => [
			.. attributes.Select(attribute => ToModel(attribute, target)).OfType<AttributeModel>()
		];
	}

	private static AttributeModel? ToModel(AttributeData attribute, AttributeTarget target) {
		if (attribute.AttributeClass is not { } type || !_names.Contains(type.ToDisplayString())) return null;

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

	private static string? ToText(TypedConstant argument) =>
		argument is { Kind: TypedConstantKind.Primitive, Value: { } value }
			? SymbolDisplay.FormatPrimitive(value, true, false)
			: null;
}
