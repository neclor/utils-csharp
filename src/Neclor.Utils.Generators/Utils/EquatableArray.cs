using System.Collections;

namespace Neclor.Utils.Generators;

internal readonly struct EquatableArray<T>(T[] items) : IEquatable<EquatableArray<T>>, IEnumerable<T> {
	private readonly T[]? _items = items;

	public int Count => _items?.Length ?? 0;

	public T this[int index] => (_items ?? [])[index];

	public bool Equals(EquatableArray<T> other) {
		if (Count != other.Count) return false;

		for (int i = 0; i < Count; i++) {
			if (!EqualityComparer<T>.Default.Equals(this[i], other[i])) return false;
		}

		return true;
	}

	public override bool Equals(object? obj) => obj is EquatableArray<T> other && Equals(other);

	public override int GetHashCode() {
		int hash = 17;
		foreach (T item in this) {
			hash = unchecked(hash * 31 + (item is null ? 0 : EqualityComparer<T>.Default.GetHashCode(item)));
		}

		return hash;
	}

	public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)(_items ?? [])).GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	public static bool operator ==(EquatableArray<T> left, EquatableArray<T> right) => left.Equals(right);

	public static bool operator !=(EquatableArray<T> left, EquatableArray<T> right) => !left.Equals(right);
}

internal static class EquatableArrayExtensions {
	extension<T>(IEnumerable<T> source) {
		public EquatableArray<T> ToEquatableArray() => new([.. source]);
	}
}
