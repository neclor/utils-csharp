using Neclor.Utils.Generators.Utils.Text;

namespace Neclor.Utils.Generators;

internal interface ICodeModel {
	void Write(CodeWriter writer);
}

internal static class ICodeModelExtensions {
	extension(IReadOnlyList<ICodeModel> models) {
		public void WriteAll(CodeWriter writer) {
			for (int i = 0; i < models.Count; i++) {
				if (i > 0) writer.Line();
				models[i].Write(writer);
			}
		}
	}
}
