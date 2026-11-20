using System.Text;

namespace Neclor.Utils.Generators;

internal sealed class CodeWriter {
	private const string Indent = "    ";

	private readonly StringBuilder _builder = new();
	private int _level;

	public CodeWriter Line(string text = "") {
		if (text.Length > 0) {
			for (int i = 0; i < _level; i++) {
				_builder.Append(Indent);
			}

			_builder.Append(text);
		}

		_builder.Append('\n');
		return this;
	}

	public BlockScope Block(string header) {
		Line(header + " {");
		_level++;
		return new(this);
	}

	public override string ToString() => _builder.ToString();

	public readonly struct BlockScope(CodeWriter writer) : IDisposable {
		public void Dispose() {
			writer._level--;
			writer.Line("}");
		}
	}
}
