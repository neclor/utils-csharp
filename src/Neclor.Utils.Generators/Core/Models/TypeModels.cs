using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Neclor.Utils.Generators.Utils.Collections;
using Neclor.Utils.Generators.Utils.Text;

namespace Neclor.Utils.Generators;

internal abstract record TypeModel(
	Accessibility Accessibility,
	bool IsPartial,
	string Name,
	EquatableArray<ICodeModel> Members
) : ICodeModel {
	protected abstract string Modifiers { get; }

	protected abstract string Keyword { get; }

	public void Write(CodeWriter writer) {
		string partial = IsPartial ? "partial " : "";

		using (writer.Block($"{SyntaxFacts.GetText(Accessibility)} {Modifiers}{partial}{Keyword} {Name}")) {
			Members.WriteAll(writer);
		}
	}
}

internal sealed record ClassModel(
	Accessibility Accessibility,
	bool IsPartial,
	string Name,
	EquatableArray<ICodeModel> Members,
	ClassKind Kind = ClassKind.Class
) : TypeModel(Accessibility, IsPartial, Name, Members) {
	protected override string Modifiers => Kind switch {
		ClassKind.Class or ClassKind.Record => "",
		ClassKind.StaticClass => "static ",
		ClassKind.AbstractClass or ClassKind.AbstractRecord => "abstract ",
		ClassKind.SealedClass or ClassKind.SealedRecord => "sealed ",
		ClassKind.ClosedClass or ClassKind.ClosedRecord => "closed ",
		_ => throw new InvalidOperationException($"Unsupported class kind: {Kind}")
	};

	protected override string Keyword => Kind is ClassKind.Record or ClassKind.AbstractRecord or ClassKind.SealedRecord or ClassKind.ClosedRecord ? "record" : "class";
}

// A struct, a record struct or a ref struct.
internal sealed record StructModel(
	Accessibility Accessibility,
	bool IsPartial,
	string Name,
	EquatableArray<ICodeModel> Members,
	StructKind Kind = StructKind.Plain,
	bool IsReadOnly = false
) : TypeModel(Accessibility, IsPartial, Name, Members) {
	protected override string Modifiers => (IsReadOnly ? "readonly " : "") + (Kind == StructKind.Ref ? "ref " : "");

	protected override string Keyword => Kind == StructKind.Record ? "record struct" : "struct";
}

// Every valid combination: static, abstract, sealed and closed exclude each other, a record cannot be static.
internal enum ClassKind {
	Class,
	StaticClass,
	AbstractClass,
	SealedClass,
	ClosedClass,
	Record,
	AbstractRecord,
	SealedRecord,
	ClosedRecord
}

// Record and ref exclude each other.
internal enum StructKind {
	Plain,
	Record,
	Ref
}
