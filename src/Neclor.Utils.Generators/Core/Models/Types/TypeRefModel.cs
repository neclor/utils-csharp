using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators.Models;

internal sealed record TypeRefModel {
	public string FullName { get; }

	internal TypeRefModel(string fullName) => FullName = fullName;

	public static TypeRefModel Named(string @namespace, string name, params TypeRefModel[] typeArguments) => new(
		typeArguments.Length == 0
			? $"global::{@namespace}.{name}"
			: $"global::{@namespace}.{name}<{string.Join(", ", typeArguments.Select(static t => t.FullName))}>"
	);

	public static TypeRefModel TypeParameter(string name) => new(name);

	public TypeRefModel MakeNullable() => new(FullName + "?");

	public TypeRefModel MakeArray() => new(FullName + "[]");

	public override string ToString() => FullName;
}

internal static class TypeRefModelExtensions {
	extension(ITypeSymbol type) {
		public TypeRefModel ToTypeRefModel() => new(type.ToFullName());
	}
}
