using System.Text;
using Microsoft.CodeAnalysis;
using Neclor.Utils.Generators.Collections;

namespace Neclor.Utils.Generators.Models;

[Flags]
internal enum MemberModifiers {
	None = 0,
	Static = 1 << 0,
	Extern = 1 << 1,
	New = 1 << 2,
	Virtual = 1 << 3,
	Abstract = 1 << 4,
	Sealed = 1 << 5,
	Override = 1 << 6,
	Readonly = 1 << 7,
	Unsafe = 1 << 8,
	Required = 1 << 9,
	Async = 1 << 10,
	Partial = 1 << 11
}

internal sealed record MemberModel(
	TypeRefModel Type,
	MemberKindModel Kind,
	Accessibility Accessibility = Accessibility.Public,
	MemberModifiers Modifiers = MemberModifiers.None,
	RefKind ReturnRefKind = RefKind.None,
	EquatableArray<AttributeModel> Attributes = default,
	string? InheritDocFrom = null
) : ICodeModel {
	public void Write(CodeWriter writer) {
		if (InheritDocFrom is not null) writer.Line($"/// <inheritdoc cref=\"{InheritDocFrom}\"/>");

		Attributes.WriteLines(writer);
		writer.Write($"{Accessibility.ToText()}{GetModifiers().ToText()}{ReturnRefKind.ToReturnText()}{Type} ");
		Kind.Write(writer);
	}

	private MemberModifiers GetModifiers() =>
		Type.IsUnsafe
		|| (
			Kind is IHasParameters { Parameters: var parameters }
			&& parameters.Any(static p => p.Type.IsUnsafe)
		)
			? Modifiers | MemberModifiers.Unsafe
			: Modifiers;
}

internal closed record MemberKindModel : ICodeModel {
	public abstract void Write(CodeWriter writer);

	protected static void WriteAccessors(CodeWriter writer, GetterModel? getter, SetterModel? setter) {
		using (writer.Block()) {
			getter?.Write(writer);
			setter?.Write(writer);
		}
	}
}

internal sealed record MethodKindModel(
	DeclarationNameModel Name,
	BodyModel Body,
	EquatableArray<ParameterModel> Parameters = default
) : MemberKindModel, IHasParameters {
	public override void Write(CodeWriter writer) {
		writer.Write($"{Name}({Parameters.ToDeclarationsText()}){Name.ConstraintClausesText}");
		Body.Write(writer);
	}
}

internal sealed record PropertyKindModel(
	string Name,
	GetterModel? Getter,
	SetterModel? Setter = null
) : MemberKindModel {
	public override void Write(CodeWriter writer) {
		writer.Write(Name.ToIdentifier());
		WriteAccessors(writer, Getter, Setter);
	}
}

internal sealed record IndexerKindModel(
	EquatableArray<ParameterModel> Parameters,
	GetterModel? Getter,
	SetterModel? Setter = null
) : MemberKindModel, IHasParameters {
	public override void Write(CodeWriter writer) {
		writer.Write($"this[{Parameters.ToDeclarationsText()}]");
		WriteAccessors(writer, Getter, Setter);
	}
}

internal static class MemberModifiersExtensions {
	extension(MemberModifiers modifiers) {
		public string ToText() {
			StringBuilder text = new();
			for (MemberModifiers flag = MemberModifiers.Static; flag <= MemberModifiers.Partial; flag = (MemberModifiers)((int)flag << 1)) {
				if ((modifiers & flag) != 0) text.Append(flag.ToKeyword());
			}

			return text.ToString();
		}

		private string ToKeyword() => modifiers switch {
			MemberModifiers.Static => "static ",
			MemberModifiers.Extern => "extern ",
			MemberModifiers.New => "new ",
			MemberModifiers.Virtual => "virtual ",
			MemberModifiers.Abstract => "abstract ",
			MemberModifiers.Sealed => "sealed ",
			MemberModifiers.Override => "override ",
			MemberModifiers.Readonly => "readonly ",
			MemberModifiers.Unsafe => "unsafe ",
			MemberModifiers.Required => "required ",
			MemberModifiers.Async => "async ",
			MemberModifiers.Partial => "partial ",
			MemberModifiers.None or _ => throw new InvalidOperationException($"Not a single modifier: {modifiers}")
		};
	}
}
