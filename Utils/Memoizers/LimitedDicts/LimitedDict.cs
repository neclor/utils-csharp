using System.Diagnostics.CodeAnalysis;

namespace Neclor.Commons.Utils;

public class LimitedDict<TKey, TValue> where TKey : notnull {

	private readonly int _capacity;

	private readonly Dictionary<TKey, TValue> _dictionary = [];
	private readonly Queue<TKey> _queue = [];

	public int Count => _dictionary.Count;

	public LimitedDict(int capacity) {
		if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be greater than zero.");
		_capacity = capacity;
	}

	public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value) => _dictionary.TryGetValue(key, out value);

	public void TryAdd(TKey key, TValue value) {
		if (_dictionary.ContainsKey(key)) return;

		if (_dictionary.Count >= _capacity) {
			TKey oldestKey = _queue.Dequeue();
			_dictionary.Remove(oldestKey);
		}

		if (_dictionary.TryAdd(key, value)) {
			_queue.Enqueue(key);
		}
	}
}
