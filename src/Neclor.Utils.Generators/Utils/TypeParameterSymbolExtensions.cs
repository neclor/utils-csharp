using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators;

internal static class TypeParameterSymbolExtensions {
	extension(ITypeParameterSymbol typeParameter) {
		public string GetConstraintsText() {
			List<string> constraints = [];

			if (typeParameter.HasUnmanagedTypeConstraint) constraints.Add("unmanaged");
			else if (typeParameter.HasValueTypeConstraint) constraints.Add("struct");
			else if (typeParameter.HasReferenceTypeConstraint) constraints.Add(typeParameter.ReferenceTypeConstraintNullableAnnotation == NullableAnnotation.Annotated ? "class?" : "class");
			else if (typeParameter.HasNotNullConstraint) constraints.Add("notnull");

			constraints.AddRange(typeParameter.ConstraintTypes.Select(static type => type.ToFullName()));

			if (typeParameter.HasConstructorConstraint && !typeParameter.HasValueTypeConstraint && !typeParameter.HasUnmanagedTypeConstraint) constraints.Add("new()");
			if (typeParameter.AllowsRefLikeType) constraints.Add("allows ref struct");

			return string.Join(", ", constraints);
		}
	}
}
