using Neclor.Utils.Generators.Collections;
using Neclor.Utils.Generators.Models;

namespace Neclor.Utils.Generators.Models;

internal sealed record ExtensionModel(
	ParameterModel Receiver,
	EquatableArray<TypeParameterModel> TypeParameters = default,
	EquatableArray<ICodeModel> Members = default
) : ICodeModel {
	private DeclarationNameModel Name => new("extension", TypeParameters);

	public void Write(CodeWriter writer) {
		using (writer.Block($"{Name}({Receiver.Declaration}){Name.ConstraintClausesText}")) {
			Members.WriteAll(writer);
		}
	}
}
