namespace Neclor.Utils.Generators;

// A parameter of a generated member. Declaration is used in a signature, Argument when the parameter is passed on.
internal sealed record ParameterModel(string Declaration, string Argument);

internal static class ParameterModelExtensions {
	extension(IEnumerable<ParameterModel> parameters) {
		public string JoinDeclarations() => string.Join(", ", parameters.Select(static p => p.Declaration));

		public string JoinArguments() => string.Join(", ", parameters.Select(static p => p.Argument));
	}
}
