namespace Neclor.Utils.Generators;

internal enum MemberKind {
	Method,
	Property,
	Indexer
}

internal sealed record MemberModel(
	MemberKind Kind,
	string Accessibility,
	string Name,
	string Type,
	bool ReturnsByRef,
	EquatableArray<TypeParameterModel> TypeParameters,
	EquatableArray<ParameterModel> Parameters,
	string? GetterModifier,
	string? SetterModifier
);
