using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators.Utils.Symbols;

internal static class SymbolFormats {
	// Name with type parameters: "Name<T>".
	public static SymbolDisplayFormat Name { get; } = new(
		genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
		miscellaneousOptions: SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers
	);

	// Fully qualified type: "global::System.Collections.Generic.List<string?>".
	public static SymbolDisplayFormat FullName { get; } = SymbolDisplayFormat.FullyQualifiedFormat
		.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

	// Member without parameters: "ref int Name<T>". For a type it is the same as FullName.
	public static SymbolDisplayFormat Signature { get; } = FullName
		.WithMemberOptions(SymbolDisplayMemberOptions.IncludeType | SymbolDisplayMemberOptions.IncludeRef);

	// Signature followed by the constraints of its own type parameters: "ref int Name<T> where T : class".
	public static SymbolDisplayFormat SignatureWithConstraints { get; } = Signature
		.AddGenericsOptions(SymbolDisplayGenericsOptions.IncludeTypeConstraints);

	// Parameter without default value: "scoped ref int x".
	// The default value is added separately: the built-in one does not always compile, for example for enums.
	public static SymbolDisplayFormat Parameter { get; } = FullName
		.WithParameterOptions(
			SymbolDisplayParameterOptions.IncludeType
			| SymbolDisplayParameterOptions.IncludeName
			| SymbolDisplayParameterOptions.IncludeParamsRefOut
			| SymbolDisplayParameterOptions.IncludeModifiers
		);
}
