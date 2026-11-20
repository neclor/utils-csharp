using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Neclor.Utils.Generators;

internal static class TypeSymbolExtensions {
	private static readonly SymbolDisplayFormat _fullNameFormat = SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

	extension(ITypeSymbol type) {
		public string ToFullName() => type.ToDisplayString(_fullNameFormat);

		public string ToConstantText(object? value) {
			bool isNullable = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T };

			if (value is null) return type.IsReferenceType || isNullable ? "null" : "default";

			ITypeSymbol underlying = isNullable ? ((INamedTypeSymbol)type).TypeArguments[0] : type;

			return underlying is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType
				? enumType.ToEnumConstantText(value)
				: SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false) ?? "default";
		}
	}

	extension(INamedTypeSymbol enumType) {
		private string ToEnumConstantText(object value) {
			string typeName = enumType.ToFullName();

			foreach (IFieldSymbol field in enumType.GetMembers().OfType<IFieldSymbol>()) {
				if (field.HasConstantValue && Equals(field.ConstantValue, value)) return $"{typeName}.{field.Name.ToIdentifier()}";
			}

			string number = SymbolDisplay.FormatPrimitive(value, quoteStrings: false, useHexadecimalNumbers: false) ?? "0";
			return number.StartsWith("-", StringComparison.Ordinal) ? $"({typeName})({number})" : $"({typeName}){number}";
		}
	}
}
