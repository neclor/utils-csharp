using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators;

internal static class RefKindExtensions {
	extension(RefKind refKind) {
		public string ToDeclarationPrefix()
			=> refKind switch {
				RefKind.Ref => "ref ",
				RefKind.Out => "out ",
				RefKind.In => "in ",
				RefKind.RefReadOnly or RefKind.RefReadOnlyParameter => "ref readonly ",
				_ => ""
			};

		public string ToArgumentPrefix()
			=> refKind switch {
				RefKind.Ref => "ref ",
				RefKind.Out => "out ",
				RefKind.In or RefKind.RefReadOnlyParameter => "in ",
				_ => ""
			};
	}
}
