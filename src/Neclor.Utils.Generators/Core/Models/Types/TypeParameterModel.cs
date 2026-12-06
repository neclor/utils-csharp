using Microsoft.CodeAnalysis;
using Neclor.Utils.Generators;
using Neclor.Utils.Generators.Collections;
using Neclor.Utils.Generators.Models;

namespace Neclor.Utils.Generators.Models;

internal sealed record TypeParameterModel(
	string Name,
	VarianceKind Variance = VarianceKind.None,
	EquatableArray<ConstraintModel> Constraints = default,
	EquatableArray<AttributeModel> Attributes = default
) {
	public string Declaration => Attributes.ToInlineText() + Variance switch {
		VarianceKind.None => "",
		VarianceKind.In => "in ",
		VarianceKind.Out => "out ",
		_ => throw new InvalidOperationException($"Unsupported variance: {Variance}")
	}
	+ Name.ToIdentifier();
}

internal enum ConstraintKeyword {
	Class,
	NullableClass,
	Struct,
	Unmanaged,
	NotNull,
	Default,
	New,
	AllowsRefStruct
}

internal readonly union ConstraintModel(TypeRefModel, ConstraintKeyword) {
	public override string ToString() => Value switch {
		TypeRefModel type => type.FullName,
		ConstraintKeyword keyword => keyword switch {
			ConstraintKeyword.Class => "class",
			ConstraintKeyword.NullableClass => "class?",
			ConstraintKeyword.Struct => "struct",
			ConstraintKeyword.Unmanaged => "unmanaged",
			ConstraintKeyword.NotNull => "notnull",
			ConstraintKeyword.Default => "default",
			ConstraintKeyword.New => "new()",
			ConstraintKeyword.AllowsRefStruct => "allows ref struct",
			_ => throw new InvalidOperationException($"Unsupported constraint: {keyword}")
		},
		_ => throw new InvalidOperationException("Empty constraint.")
	};
}

internal static class TypeParameterModelExtensions {
	extension(EquatableArray<TypeParameterModel> typeParameters) {
		public string ToTypeParametersText() => typeParameters.Count == 0
			? ""
			: $"<{string.Join(", ", typeParameters.Select(static p => p.Declaration))}>";

		public string ToConstraintClausesText() => string.Concat(
			typeParameters
				.Where(static p => p.Constraints.Count > 0)
				.Select(static p => $" where {p.Name.ToIdentifier()} : {string.Join(", ", p.Constraints)}")
		);
	}

	extension(ITypeParameterSymbol parameter) {
		public TypeParameterModel ToTypeParameterModel() => new(parameter.Name, parameter.Variance, parameter.GetConstraints());

		private EquatableArray<ConstraintModel> GetConstraints() {
			List<ConstraintModel> constraints = [];

			ConstraintKeyword? primary = parameter switch {
				{ HasReferenceTypeConstraint: true } => parameter.ReferenceTypeConstraintNullableAnnotation == NullableAnnotation.Annotated ? ConstraintKeyword.NullableClass : ConstraintKeyword.Class,
				{ HasUnmanagedTypeConstraint: true } => ConstraintKeyword.Unmanaged,
				{ HasValueTypeConstraint: true } => ConstraintKeyword.Struct,
				{ HasNotNullConstraint: true } => ConstraintKeyword.NotNull,
				_ => null
			};

			if (primary is { } keyword) constraints.Add(keyword);

			constraints.AddRange(parameter.ConstraintTypes.Select(static type => (ConstraintModel)type.ToTypeRefModel()));

			if (parameter.HasConstructorConstraint) constraints.Add(ConstraintKeyword.New);

			if (parameter.AllowsRefLikeType) constraints.Add(ConstraintKeyword.AllowsRefStruct);

			return [.. constraints];
		}
	}
}
