using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neclor.Utils.Generators;

internal sealed partial class ForwardersGenerator {
	private static ParameterListSyntax GetReceiverParameter(INamedTypeSymbol type, string receiverName)
		=> SyntaxFactory.ParameterList(SyntaxFactory.SingletonSeparatedList(SyntaxFactory.Parameter(SyntaxFactory.Identifier(receiverName)).WithType(type.GetGenericTypeSyntax())));

	private static TypeParameterListSyntax? GetExtensionTypeParameterList(INamedTypeSymbol type)
		=> type.GetTypeParameterList() is { } list
			? list.WithParameters(SyntaxFactory.SeparatedList(list.Parameters.Select(static p => p.WithVarianceKeyword(default))))
			: null;

	private static SyntaxList<UsingDirectiveSyntax> GetUsings(INamedTypeSymbol type)
		=> type.GetSourceUsings().EnsureUsing("System.Runtime.CompilerServices");

	private static string ExtensionClassName(string interfaceName) {
		string baseName = interfaceName.Length > 1 && interfaceName[0] == 'I' && char.IsUpper(interfaceName[1])
			? interfaceName.Substring(1)
			: interfaceName;

		return $"{baseName}ForwardersExtensions";
	}

	private static string CreateFilename(INamedTypeSymbol type) {
		string ns = type.ContainingNamespace.IsGlobalNamespace ? "" : type.ContainingNamespace.ToDisplayString();
		return $"{ns}.{type.Name}`{type.Arity}ForwardersExtensions.g.cs".ToValidFileNameSegment(".`_");
	}
}
