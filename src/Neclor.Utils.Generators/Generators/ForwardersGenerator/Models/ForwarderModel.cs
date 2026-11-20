namespace Neclor.Utils.Generators;

internal sealed record ForwarderModel(
	string? Namespace,
	string ClassAccessibility,
	string ClassName,
	string FileName,
	string ReceiverType,
	string ReceiverName,
	EquatableArray<TypeParameterModel> TypeParameters,
	EquatableArray<MemberModel> Members
);
