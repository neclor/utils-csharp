using Microsoft.CodeAnalysis;
using Neclor.Utils.Generators.Collections;
using Neclor.Utils.Generators.Diagnostics;

namespace Neclor.Utils.Generators;

internal sealed record Result<T>(T? Value, EquatableArray<DiagnosticInfo> Diagnostics = default) where T : class {
	public static Result<T> FromDiagnostic(DiagnosticDescriptor descriptor, string argument, LocationInfo? location) =>
		new(null, [new(descriptor, argument, location)]);
}
