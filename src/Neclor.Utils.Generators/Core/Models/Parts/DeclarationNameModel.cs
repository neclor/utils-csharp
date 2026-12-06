using Microsoft.CodeAnalysis;
using Neclor.Utils.Generators.Collections;

namespace Neclor.Utils.Generators.Models;

internal sealed record DeclarationNameModel(string Name, EquatableArray<TypeParameterModel> TypeParameters = default) {
	public DeclarationNameModel(string name) : this(name, []) { }

	public string ConstraintClausesText => TypeParameters.ToConstraintClausesText();

	public override string ToString() => Name.ToIdentifier() + TypeParameters.ToTypeParametersText();
}

internal static class DeclarationNameModelExtensions {
	extension(IMethodSymbol method) {
		public DeclarationNameModel ToDeclarationNameModel() =>
			new(method.Name, [.. method.TypeParameters.Select(static p => p.ToTypeParameterModel())]);
	}
}
