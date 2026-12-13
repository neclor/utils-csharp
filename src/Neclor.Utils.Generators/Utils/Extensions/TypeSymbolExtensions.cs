using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Neclor.Utils.Generators;

internal static class TypeSymbolExtensions {
	extension(ITypeSymbol type) {
		public bool IsUnsafe() => type switch {
			IPointerTypeSymbol or IFunctionPointerTypeSymbol => true,
			IArrayTypeSymbol array => array.ElementType.IsUnsafe(),
			INamedTypeSymbol named => named.TypeArguments.Any(static argument => argument.IsUnsafe()),
			_ => false
		};

		public string ToFullName() => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier));

		public string ToDefaultValueCode(object? value) {
			if (value is null) return "default";

			ITypeSymbol valueType = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
				? nullable.TypeArguments[0]
				: type;

			return valueType is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType
				? enumType.ToEnumValueCode(value)
				: ToLiteralCode(value);
		}
	}

	extension(INamedTypeSymbol enumType) {
		private string ToEnumValueCode(object value) {
			string enumName = enumType.ToFullName();
			IFieldSymbol? member = enumType.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(field => field.HasConstantValue && Equals(field.ConstantValue, value));

			return member is null
				? $"({enumName})({ToLiteralCode(value)})"
				: $"{enumName}.{member.Name.ToIdentifier()}";
		}
	}

	private static string ToLiteralCode(object value) => value switch {
		float.NaN => "float.NaN",
		float.PositiveInfinity => "float.PositiveInfinity",
		float.NegativeInfinity => "float.NegativeInfinity",
		double.NaN => "double.NaN",
		double.PositiveInfinity => "double.PositiveInfinity",
		double.NegativeInfinity => "double.NegativeInfinity",
		float number => SyntaxFactory.Literal(number).Text,
		decimal number => SyntaxFactory.Literal(number).Text,
		_ => SymbolDisplay.FormatPrimitive(value, true, false) ?? "default"
	};
}
