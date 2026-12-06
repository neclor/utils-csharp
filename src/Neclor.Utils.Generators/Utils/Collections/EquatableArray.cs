using System.Collections;
using System.Runtime.CompilerServices;

namespace Neclor.Utils.Generators.Collections;

[CollectionBuilder(typeof(EquatableArray), nameof(EquatableArray.Create))]
internal readonly struct EquatableArray<T>(IEnumerable<T> items) : IEquatable<EquatableArray<T>>, IReadOnlyList<T> {
	public int Count => Items.Length;

	public T this[int index] => Items[index];

	private T[] Items { get => field ?? []; } = [.. items];

	public bool Equals(EquatableArray<T> other) {
		if (Count != other.Count) return false;

		for (int i = 0; i < Count; i++) {
			if (!EqualityComparer<T>.Default.Equals(this[i], other[i])) return false;
		}

		return true;
	}

	public override bool Equals(object? obj) => obj is EquatableArray<T> other && Equals(other);

	public override int GetHashCode() => this.Aggregate(17, static (current, item) => unchecked((current * 31) + (item is null ? 0 : EqualityComparer<T>.Default.GetHashCode(item))));

	public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)Items).GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	public static bool operator ==(EquatableArray<T> left, EquatableArray<T> right) => left.Equals(right);

	public static bool operator !=(EquatableArray<T> left, EquatableArray<T> right) => !left.Equals(right);
}

internal static class EquatableArray {
	public static EquatableArray<T> Create<T>(ReadOnlySpan<T> items) => new([.. items]);
}

internal static class EquatableArrayExtensions {
	extension<T>(IEnumerable<T> source) {
		public EquatableArray<T> ToEquatableArray() => [.. source];
	}
}
