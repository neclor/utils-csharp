using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators.Models;

internal sealed record TypeRefModel {
	public string FullName { get; }

	public bool IsUnsafe { get; }

	internal TypeRefModel(string fullName, bool isUnsafe = false) {
		FullName = fullName;
		IsUnsafe = isUnsafe;
	}

	public static TypeRefModel Named(string @namespace, string name, params TypeRefModel[] typeArguments) => new(
		typeArguments.Length == 0
			? $"global::{@namespace}.{name}"
			: $"global::{@namespace}.{name}<{string.Join(", ", typeArguments.Select(static t => t.FullName))}>",
		typeArguments.Any(static t => t.IsUnsafe)
	);

	public static TypeRefModel TypeParameter(string name) => new(name);

	public TypeRefModel MakeNullable() => new(FullName + "?", IsUnsafe);

	public TypeRefModel MakeArray() => new(FullName + "[]", IsUnsafe);

	public override string ToString() => FullName;
}

internal static class TypeRefModelExtensions {
	extension(ITypeSymbol type) {
		public TypeRefModel ToTypeRefModel() => new(type.ToFullName(), type.IsUnsafe());
	}
}
