using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Neclor.Utils.Generators.Diagnostics;

internal sealed record LocationInfo(string FilePath, TextSpan Span, LinePositionSpan LineSpan) {
	public static LocationInfo? From(Location? location) => location is { IsInSource: true, SourceTree: { } tree }
		? new(tree.FilePath, location.SourceSpan, location.GetLineSpan().Span)
		: null;

	public Location ToLocation() => Location.Create(FilePath, Span, LineSpan);
}
