using System.Text;
using Microsoft.CodeAnalysis;
using Neclor.Utils.Generators.Collections;

namespace Neclor.Utils.Generators.Models;

[Flags]
internal enum TypeModifiers {
	None = 0,
	New = 1 << 0,
	Unsafe = 1 << 1,
	File = 1 << 2
}

internal sealed record TypeModel(
	TypeKindModel Kind,
	DeclarationNameModel Name,
	Accessibility Accessibility = Accessibility.Public,
	TypeModifiers Modifiers = TypeModifiers.None,
	bool IsPartial = false,
	EquatableArray<TypeRefModel> BaseTypes = default,
	EquatableArray<ICodeModel> Members = default,
	EquatableArray<AttributeModel> Attributes = default
) : ICodeModel {
	public void Write(CodeWriter writer) {
		Attributes.WriteLines(writer);

		using (writer.Block(GetHeader())) {
			Members.WriteAll(writer);
		}
	}

	private string GetHeader() {
		(string modifiers, string keyword, EquatableArray<ParameterModel>? primaryConstructor) = Kind switch {
			ClassKindModel kind => (kind.Modifier.ToText(), "class", kind.PrimaryConstructor),
			RecordClassKindModel kind => (kind.Modifier.ToText(), "record", kind.PrimaryConstructor),
			StructKindModel kind => (GetText(kind.IsReadOnly, kind.IsRef), "struct", kind.PrimaryConstructor),
			RecordStructKindModel kind => (GetText(kind.IsReadOnly), "record struct", kind.PrimaryConstructor),
			InterfaceKindModel => ("", "interface", null),
			_ => throw new ArgumentOutOfRangeException()
		};

		StringBuilder header = new();

		header.Append(Modifiers.HasFlag(TypeModifiers.File) ? "file " : Accessibility.ToText());
		if (Modifiers.HasFlag(TypeModifiers.New)) header.Append("new ");
		header.Append(modifiers);
		if (Modifiers.HasFlag(TypeModifiers.Unsafe)) header.Append("unsafe ");
		if (IsPartial) header.Append("partial ");
		header.Append(keyword).Append(' ').Append(Name);
		if (primaryConstructor is { } parameters) header.Append('(').Append(parameters.ToDeclarationsText()).Append(')');
		if (BaseTypes.Count > 0) header.Append(" : ").Append(string.Join(", ", BaseTypes));
		header.Append(Name.ConstraintClausesText);

		return header.ToString();
	}

	private static string GetText(bool isReadOnly, bool isRef = false) => (isReadOnly ? "readonly " : "") + (isRef ? "ref " : "");
}

internal enum ClassModifier {
	None,
	Static,
	Abstract,
	Sealed,
	Closed
}

internal enum RecordModifier {
	None,
	Abstract,
	Sealed,
	Closed
}

internal closed record TypeKindModel;

internal sealed record ClassKindModel(
	ClassModifier Modifier = ClassModifier.None,
	EquatableArray<ParameterModel>? PrimaryConstructor = null
) : TypeKindModel, IHasParameters {
	EquatableArray<ParameterModel> IHasParameters.Parameters => PrimaryConstructor ?? default;
}

internal sealed record RecordClassKindModel(
	RecordModifier Modifier = RecordModifier.None,
	EquatableArray<ParameterModel>? PrimaryConstructor = null
) : TypeKindModel, IHasParameters {
	EquatableArray<ParameterModel> IHasParameters.Parameters => PrimaryConstructor ?? default;
}

internal sealed record StructKindModel(
	bool IsReadOnly = false,
	bool IsRef = false,
	EquatableArray<ParameterModel>? PrimaryConstructor = null
) : TypeKindModel, IHasParameters {
	EquatableArray<ParameterModel> IHasParameters.Parameters => PrimaryConstructor ?? default;
}

internal sealed record RecordStructKindModel(
	bool IsReadOnly = false,
	EquatableArray<ParameterModel>? PrimaryConstructor = null
) : TypeKindModel, IHasParameters {
	EquatableArray<ParameterModel> IHasParameters.Parameters => PrimaryConstructor ?? default;
}

internal sealed record InterfaceKindModel : TypeKindModel;

internal static class TypeModifierExtensions {
	extension(ClassModifier modifier) {
		public string ToText() => modifier switch {
			ClassModifier.None => "",
			ClassModifier.Static => "static ",
			ClassModifier.Abstract => "abstract ",
			ClassModifier.Sealed => "sealed ",
			ClassModifier.Closed => "closed ",
			_ => throw new InvalidOperationException($"Unsupported class modifier: {modifier}")
		};
	}

	extension(RecordModifier modifier) {
		public string ToText() => modifier switch {
			RecordModifier.None => "",
			RecordModifier.Abstract => "abstract ",
			RecordModifier.Sealed => "sealed ",
			RecordModifier.Closed => "closed ",
			_ => throw new InvalidOperationException($"Unsupported record modifier: {modifier}")
		};
	}
}
