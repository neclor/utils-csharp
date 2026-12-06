using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Neclor.Utils.Generators;

internal static class ModifierExtensions {
	extension(Accessibility accessibility) {
		public string ToText() => accessibility == Accessibility.NotApplicable ? "" : SyntaxFacts.GetText(accessibility) + " ";
	}

	extension(RefKind refKind) {
		public string ToReturnText() => refKind switch {
			RefKind.None => "",
			RefKind.Ref => "ref ",
			RefKind.RefReadOnly => "ref readonly ",
			RefKind.Out or RefKind.RefReadOnlyParameter or _ => throw new InvalidOperationException($"Unsupported return ref kind: {refKind}")
		};
	}
}
