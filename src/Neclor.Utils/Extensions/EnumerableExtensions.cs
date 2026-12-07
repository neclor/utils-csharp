using System.Diagnostics.CodeAnalysis;

namespace Neclor.Utils;

public static class EnumerableExtensions {
	extension<T>(IEnumerable<T> source) {
		public bool TryFirst([MaybeNullWhen(false)] out T value) {
			foreach (T item in source) {
				value = item;
				return true;
			}

			value = default;
			return false;
		}

		public bool TryFirst(Func<T, bool> predicate, [MaybeNullWhen(false)] out T value) {
			ArgumentNullException.ThrowIfNull(predicate);

			foreach (T item in source) {
				if (!predicate(item)) continue;

				value = item;
				return true;
			}

			value = default;
			return false;
		}
	}
}
