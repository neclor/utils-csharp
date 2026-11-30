using Neclor.Utils.Generators.Utils.Collections;
using Neclor.Utils.Generators.Utils.Text;

namespace Neclor.Utils.Generators;

// An "extension(ReceiverType ReceiverName)" block with any content.
internal sealed record ExtensionModel(
	string TypeParameters,
	string ReceiverType,
	string ReceiverName,
	string Constraints,
	EquatableArray<ICodeModel> Members
) : ICodeModel {
	public void Write(CodeWriter writer) {
		using (writer.Block($"extension{TypeParameters}({ReceiverType} {ReceiverName}){Constraints}")) {
			Members.WriteAll(writer);
		}
	}
}
