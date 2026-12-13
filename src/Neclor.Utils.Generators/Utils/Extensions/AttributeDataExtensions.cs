using Microsoft.CodeAnalysis;
using Neclor.Utils.Generators.Diagnostics;

namespace Neclor.Utils.Generators;

internal static class AttributeDataExtensions {
	extension(AttributeData attribute) {
		public LocationInfo? GetLocationInfo(CancellationToken cancellationToken) =>
			LocationInfo.From(attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation());

		public bool Is<TAttribute>() where TAttribute : Attribute =>
			attribute.AttributeClass?.ToDisplayString() == typeof(TAttribute).FullName;

		public ITypeSymbol? GetTypeArgument() => attribute.ConstructorArguments.FirstOrDefault().Value as ITypeSymbol;

		public bool IsSameApplicationAs(AttributeData other) =>
			attribute.ApplicationSyntaxReference is { } first
			&& other.ApplicationSyntaxReference is { } second
			&& first.SyntaxTree == second.SyntaxTree
			&& first.Span == second.Span;
	}
}
