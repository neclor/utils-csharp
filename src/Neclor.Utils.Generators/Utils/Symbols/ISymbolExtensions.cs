using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators.Utils.Symbols;

internal static class ISymbolExtensions {
	extension(ISymbol member) {
		public ImmutableArray<IParameterSymbol> GetParameters() => member switch {
			IMethodSymbol method => method.Parameters,
			IPropertySymbol property => property.Parameters,
			_ => []
		};

		public string? GetSignatureKey() => member switch {
			IMethodSymbol { MethodKind: MethodKind.Ordinary } method => $"Method:{method.Name}:{method.TypeParameters.Length}:{method.Parameters.GetParameterSignatureKey()}",
			IPropertySymbol { IsIndexer: true } indexer => $"Indexer:{indexer.Parameters.GetParameterSignatureKey()}",
			IPropertySymbol property => $"Property:{property.Name}",
			_ => null
		};

		public bool IsExplicitInterfaceImplementation() => member switch {
			IMethodSymbol { ExplicitInterfaceImplementations.IsEmpty: false } => true,
			IPropertySymbol { ExplicitInterfaceImplementations.IsEmpty: false } => true,
			IEventSymbol { ExplicitInterfaceImplementations.IsEmpty: false } => true,
			_ => false
		};

		// " where T : class" for every type parameter of the symbol, or an empty string.
		public string ToConstraintsText() {
			string signature = member.ToDisplayString(SymbolFormats.Signature);
			return member.ToDisplayString(SymbolFormats.SignatureWithConstraints).Substring(signature.Length);
		}
	}

	extension(ImmutableArray<IParameterSymbol> parameters) {
		public string GetParameterSignatureKey() => string.Join(
			",",
			parameters.Select(static p
				=> $"{p.RefKind}:{(p.Type.TypeKind == TypeKind.Dynamic
					? "object"
					: p.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))}" // Not SymbolFormats.FullName: "string" and "string?" must give the same key.
			)
		);
	}
}
