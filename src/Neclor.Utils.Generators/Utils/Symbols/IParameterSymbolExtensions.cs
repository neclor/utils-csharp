using Microsoft.CodeAnalysis;
using Neclor.Utils.Generators.Utils.Text;

namespace Neclor.Utils.Generators.Utils.Symbols;

internal static class IParameterSymbolExtensions {
	extension(IParameterSymbol parameter) {
		public string ToDeclarationText() {
			string declaration = parameter.ToDisplayString(SymbolFormats.Parameter);

			return parameter.HasExplicitDefaultValue
				? $"{declaration} = {parameter.Type.ToDefaultValueCode(parameter.ExplicitDefaultValue)}"
				: declaration;
		}

		// ToDisplayString cannot write arguments of a call: "ref readonly" parameter is passed with "in".
		public string ToArgumentText() {
			string prefix = parameter.RefKind switch {
				RefKind.None => "",
				RefKind.Ref => "ref ",
				RefKind.Out => "out ",
				RefKind.In or RefKind.RefReadOnlyParameter => "in ",
				_ => ""
			};

			return prefix + parameter.Name.ToIdentifier();
		}
	}
}
