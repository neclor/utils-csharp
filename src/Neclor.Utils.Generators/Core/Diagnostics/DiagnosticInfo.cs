using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators.Diagnostics;

internal sealed record DiagnosticInfo(DiagnosticDescriptor Descriptor, string Argument, LocationInfo? Location) {
	public Diagnostic ToDiagnostic() =>
		Diagnostic.Create(Descriptor, Location?.ToLocation() ?? Microsoft.CodeAnalysis.Location.None, Argument);
}
