using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators;

internal static class ParameterSymbolExtensions {
	extension(IParameterSymbol parameter) {
		public string ToDeclarationText() {
			string scoped = parameter.ScopedKind != ScopedKind.None && parameter.RefKind != RefKind.Out ? "scoped " : "";
			string refPrefix = parameter.RefKind.ToDeclarationPrefix();
			string paramsPrefix = parameter.IsParams ? "params " : "";
			string defaultValue = parameter.HasExplicitDefaultValue ? " = " + parameter.Type.ToConstantText(parameter.ExplicitDefaultValue) : "";

			return $"{scoped}{refPrefix}{paramsPrefix}{parameter.Type.ToFullName()} {parameter.Name.ToIdentifier()}{defaultValue}";
		}

		public string ToArgumentText() => parameter.RefKind.ToArgumentPrefix() + parameter.Name.ToIdentifier();
	}
}
