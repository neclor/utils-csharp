using Microsoft.CodeAnalysis;
using Neclor.Utils.Generators.Collections;

namespace Neclor.Utils.Generators.Models;

internal enum AccessorKind {
	Get,
	Set,
	Init
}

internal closed record AccessorModel(
	BodyModel Body,
	Accessibility Accessibility,
	EquatableArray<AttributeModel> Attributes
) : ICodeModel {
	protected abstract AccessorKind Keyword { get; }

	public void Write(CodeWriter writer) {
		Attributes.WriteLines(writer);
		writer.Write(Accessibility.ToText() + Keyword.ToText());
		Body.Write(writer);
	}
}

internal sealed record GetterModel(
	BodyModel Body,
	Accessibility Accessibility = Accessibility.NotApplicable,
	EquatableArray<AttributeModel> Attributes = default
) : AccessorModel(Body, Accessibility, Attributes) {
	protected override AccessorKind Keyword => AccessorKind.Get;
}

internal sealed record SetterModel(
	BodyModel Body,
	bool IsInit = false,
	Accessibility Accessibility = Accessibility.NotApplicable,
	EquatableArray<AttributeModel> Attributes = default
) : AccessorModel(Body, Accessibility, Attributes) {
	protected override AccessorKind Keyword => IsInit ? AccessorKind.Init : AccessorKind.Set;
}

internal static class AccessorKindExtensions {
	extension(AccessorKind kind) {
		public string ToText() => kind switch {
			AccessorKind.Get => "get",
			AccessorKind.Set => "set",
			AccessorKind.Init => "init",
			_ => throw new InvalidOperationException($"Unsupported accessor kind: {kind}")
		};
	}
}
