using System.Collections;
using System.Collections.Immutable;

namespace Neclor.Utils.Generators;

public readonly struct EquatableArray<T>(ImmutableArray<T> array) : IReadOnlyList<T>, IEquatable<EquatableArray<T>> where T : IEquatable<T> {
	public int Length => _array.IsDefault ? 0 : _array.Length;

	int IReadOnlyCollection<T>.Count => Length;

	private readonly ImmutableArray<T> _array = array;

	public T this[int index] => _array[index];

	public static bool operator ==(EquatableArray<T> left, EquatableArray<T> right) => left.Equals(right);

	public static bool operator !=(EquatableArray<T> left, EquatableArray<T> right) => !(left == right);

	public bool Equals(EquatableArray<T> other) {
		ImmutableArray<T> bArray = other._array;
		return _array.IsDefaultOrEmpty
			? bArray.IsDefaultOrEmpty
			: !bArray.IsDefaultOrEmpty
			&& _array.Length == bArray.Length
			&& !_array.Where((e, i) => !e.Equals(bArray[i])).Any();
	}

	public override bool Equals(object? obj) => obj is EquatableArray<T> other && Equals(other);

	public IEnumerator<T> GetEnumerator()
		=> (_array.IsDefault ? ImmutableArray<T>.Empty : _array).AsEnumerable().GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	public override int GetHashCode()
		=> _array.IsDefaultOrEmpty
			? 0
			: unchecked(_array.Aggregate(42, static (acc, item) => ((acc * 31) + item?.GetHashCode()) ?? 0));
}
