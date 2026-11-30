using Neclor.Utils.Generators.Utils.Collections;
using Neclor.Utils.Generators.Utils.Text;

namespace Neclor.Utils.Generators;

// A forwarder of an interface member.
internal interface IMemberModel : ICodeModel {
	string Accessibility { get; }
	string Signature { get; }
}

internal interface INamedMemberModel : IMemberModel {
	string Name { get; }
}

internal interface IAccessorsModel : IMemberModel {
	string? GetterModifier { get; }
	string? SetterModifier { get; }
}

internal sealed record MethodModel(
	string Accessibility,
	string Signature,
	string Name,
	bool ReturnsByRef,
	string Constraints,
	EquatableArray<ParameterModel> Parameters,
	string Receiver
) : INamedMemberModel {
	public void Write(CodeWriter writer) {
		string call = $"{Receiver}.{Name}({Parameters.JoinArguments()})";

		writer.Line(MemberAttributes.Inlining)
			.Line($"{Accessibility} {Signature}({Parameters.JoinDeclarations()}){Constraints} => {(ReturnsByRef ? "ref " : "")}{call};");
	}
}

internal sealed record PropertyModel(
	string Accessibility,
	string Signature,
	string Name,
	string? GetterModifier,
	string? SetterModifier,
	string Receiver
) : INamedMemberModel, IAccessorsModel {
	public void Write(CodeWriter writer) => this.WriteAccessors(writer, Signature, $"{Receiver}.{Name}");
}

internal sealed record IndexerModel(
	string Accessibility,
	string Signature,
	EquatableArray<ParameterModel> Parameters,
	string? GetterModifier,
	string? SetterModifier,
	string Receiver
) : IAccessorsModel {
	public void Write(CodeWriter writer)
		=> this.WriteAccessors(writer, $"{Signature}[{Parameters.JoinDeclarations()}]", $"{Receiver}[{Parameters.JoinArguments()}]");
}

internal static class IAccessorsModelExtensions {
	extension(IAccessorsModel member) {
		// The common part of a property and an indexer.
		public void WriteAccessors(CodeWriter writer, string declaration, string target) {
			using (writer.Block($"{member.Accessibility} {declaration}")) {
				if (member.GetterModifier is not null) {
					writer.Line($"{MemberAttributes.Inlining} {member.GetterModifier}get => {target};");
				}

				if (member.SetterModifier is not null) {
					writer.Line($"{member.SetterModifier}set => {target} = value;");
				}
			}
		}
	}
}

internal static class MemberAttributes {
	public const string Inlining = "[MethodImpl(MethodImplOptions.AggressiveInlining)]";
}
