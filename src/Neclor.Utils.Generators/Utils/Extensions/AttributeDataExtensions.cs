using Microsoft.CodeAnalysis;
using Neclor.Utils.Generators.Diagnostics;

namespace Neclor.Utils.Generators;

internal static class AttributeDataExtensions {
	extension(AttributeData attribute) {
		public LocationInfo? GetLocationInfo(CancellationToken cancellationToken) =>
			LocationInfo.From(attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation());
	}
}