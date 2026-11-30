using Microsoft.CodeAnalysis.CSharp;

namespace Neclor.Utils.Generators.Utils.Text;

internal static class StringExtensions {
	extension(string name) {
		public string ToIdentifier() => SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None ? "@" + name : name;

		public string SanitizeFileName(string allowedChars = "") {
			char[] chars = name.ToCharArray();
			for (int i = 0; i < chars.Length; i++) {
				if (!char.IsLetterOrDigit(chars[i]) && !allowedChars.Contains(chars[i])) chars[i] = '_';
			}

			return new(chars);
		}
	}
}
