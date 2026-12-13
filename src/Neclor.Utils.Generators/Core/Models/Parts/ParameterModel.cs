using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Neclor.Utils.Generators.Collections;

namespace Neclor.Utils.Generators.Models;

internal sealed record ParameterModel(
	TypeRefModel Type,
	string Name,
	bool IsParams = false,
	bool IsScoped = false,
	RefKind RefKind = RefKind.None,
	string? DefaultValue = null,
	EquatableArray<AttributeModel> Attributes = default
) {
	public string Declaration {
		get {
			string @params = IsParams ? "params " : "";
			string scoped = IsScoped ? "scoped " : "";
			string refKind = RefKind switch {
				RefKind.None => "",
				RefKind.Ref => "ref ",
				RefKind.Out => "out ",
				RefKind.In => "in ",
				RefKind.RefReadOnlyParameter => "ref readonly ",
				_ => throw new InvalidOperationException($"Unsupported ref kind: {RefKind}")
			};
			string defaultValue = DefaultValue is null ? "" : $" = {DefaultValue}";

			return $"{Attributes.ToInlineText()}{@params}{scoped}{refKind}{Type} {Name.ToIdentifier()}{defaultValue}";
		}
	}

	public string Argument => RefKind switch {
		RefKind.None => "",
		RefKind.Ref => "ref ",
		RefKind.Out => "out ",
		RefKind.In or RefKind.RefReadOnlyParameter => "in ",
		_ => throw new InvalidOperationException($"Unsupported ref kind: {RefKind}")
	} + Name.ToIdentifier();
}

internal static class ParameterModelExtensions {
	extension(EquatableArray<ParameterModel> parameters) {
		public string ToDeclarationsText() => string.Join(", ", parameters.Select(static p => p.Declaration));

		public string ToArgumentsText() => string.Join(", ", parameters.Select(static p => p.Argument));
	}

	extension(IParameterSymbol parameter) {
		public ParameterModel ToParameterModel() => new(
			parameter.Type.ToTypeRefModel(),
			parameter.Name,
			parameter.IsParams,
			parameter.ScopedKind != ScopedKind.None && parameter.RefKind != RefKind.Out && !parameter.IsParams,
			parameter.RefKind,
			parameter.HasExplicitDefaultValue ? parameter.Type.ToDefaultValueCode(parameter.ExplicitDefaultValue) : null
		);
	}

	extension(ImmutableArray<IParameterSymbol> parameters) {
		public EquatableArray<ParameterModel> ToParameterModels() => [
			.. parameters.Select(static p => p.ToParameterModel())
		];
	}
}
