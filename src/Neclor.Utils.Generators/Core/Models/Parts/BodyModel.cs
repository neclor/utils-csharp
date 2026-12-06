using Neclor.Utils.Generators.Collections;

namespace Neclor.Utils.Generators.Models;

internal closed record BodyModel : ICodeModel {
	public abstract void Write(CodeWriter writer);
}

internal sealed record ExpressionBodyModel(string Expression, bool IsRef = false) : BodyModel {
	public override void Write(CodeWriter writer) => writer.Line($" => {(IsRef ? "ref " : "")}{Expression};");
}

internal sealed record BlockBodyModel(EquatableArray<string> Lines = default) : BodyModel {
	public override void Write(CodeWriter writer) {
		using (writer.Block()) {
			foreach (string line in Lines) {
				writer.Line(line);
			}
		}
	}
}

internal sealed record NoBodyModel : BodyModel {
	public override void Write(CodeWriter writer) => writer.Line(";");
}
