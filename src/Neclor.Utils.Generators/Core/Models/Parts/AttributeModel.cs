using Neclor.Utils.Generators.Collections;

namespace Neclor.Utils.Generators.Models;

internal enum AttributeTarget {
	None,
	Assembly,
	Module,
	Type,
	Method,
	Property,
	Field,
	Event,
	Param,
	TypeVar,
	Return
}

internal sealed record AttributeModel(TypeRefModel Type, EquatableArray<string> Arguments = default, AttributeTarget Target = AttributeTarget.None) {
	public AttributeModel(TypeRefModel type, params string[] arguments) : this(type, arguments.ToEquatableArray()) { }

	public override string ToString() {
		string arguments = Arguments.Count == 0 ? "" : $"({string.Join(", ", Arguments)})";

		return $"{Target.ToText()}{Type}{arguments}";
	}
}

internal static class AttributeModelExtensions {
	extension(EquatableArray<AttributeModel> attributes) {
		public void WriteLines(CodeWriter writer) {
			foreach (AttributeModel attribute in attributes) {
				writer.Line($"[{attribute}]");
			}
		}

		public string ToInlineText() => attributes.Count == 0 ? "" : $"[{string.Join(", ", attributes)}] ";
	}

	extension(AttributeTarget target) {
		public string ToText() => target switch {
			AttributeTarget.None => "",
			AttributeTarget.Assembly => "assembly: ",
			AttributeTarget.Module => "module: ",
			AttributeTarget.Type => "type: ",
			AttributeTarget.Method => "method: ",
			AttributeTarget.Property => "property: ",
			AttributeTarget.Field => "field: ",
			AttributeTarget.Event => "event: ",
			AttributeTarget.Param => "param: ",
			AttributeTarget.TypeVar => "typevar: ",
			AttributeTarget.Return => "return: ",
			_ => throw new InvalidOperationException($"Unsupported attribute target: {target}")
		};
	}
}
