using System.CodeDom.Compiler;
using System.Globalization;

namespace Neclor.Utils.Generators;

internal sealed class CodeWriter : IDisposable {
	private readonly IndentedTextWriter _writer = new(new StringWriter(CultureInfo.InvariantCulture), "\t") { NewLine = "\n" };

	public CodeWriter Line(string text = "") {
		if (text.Length == 0) _writer.WriteLineNoTabs(text);
		else _writer.WriteLine(text);

		return this;
	}

	public CodeWriter Write(string text = "") {
		_writer.Write(text);
		return this;
	}

	public BlockScope Block(string header = "") {
		Write(header).Line(" {");
		_writer.Indent++;
		return new(this);
	}

	public override string ToString() => _writer.InnerWriter.ToString();

	public void Dispose() => _writer.Dispose();

	public readonly struct BlockScope(CodeWriter writer) : IDisposable {
		public void Dispose() {
			writer._writer.Indent--;
			writer.Line("}");
		}
	}
}
