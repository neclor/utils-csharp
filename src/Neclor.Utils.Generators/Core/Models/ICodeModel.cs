namespace Neclor.Utils.Generators.Models;

internal interface ICodeModel {
	void Write(CodeWriter writer);
}

internal static class ICodeModelExtensions {
	extension(IReadOnlyCollection<ICodeModel> models) {
		public void WriteAll(CodeWriter writer) {
			bool first = true;
			foreach (ICodeModel model in models) {
				if (!first) writer.Line();
				first = false;
				model.Write(writer);
			}
		}
	}
}
