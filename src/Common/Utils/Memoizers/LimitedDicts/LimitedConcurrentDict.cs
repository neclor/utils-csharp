using System.Collections.Concurrent;

namespace Neclor.Commons.Utils;

public class LimitedConcurrentDict<TKey, TValue> where TKey : notnull {

	private readonly int _capacity;

	private readonly ConcurrentDictionary<TKey, TValue> _dictionary = [];
	private readonly Queue<TKey> _queue = [];

	private readonly Lock _gate = new();

	public int Count => _dictionary.Count;

	public LimitedConcurrentDict(int capacity) {
		if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be greater than zero.");
		_capacity = capacity;
	}

	public TValue GetOrAdd(TKey key, Func<TKey, TValue> valueFactory) {
		ArgumentNullException.ThrowIfNull(key);
		ArgumentNullException.ThrowIfNull(valueFactory);

		if (_dictionary.TryGetValue(key, out TValue? value)) return value;

		value = valueFactory(key);

		lock (_gate) {
			if (_dictionary.Count >= _capacity) {
				TKey oldestKey = _queue.Dequeue();
				_dictionary.TryRemove(oldestKey, out _);
			}

			if (_dictionary.TryAdd(key, value)) {
				_queue.Enqueue(key);
			}
		}

		return value;
	}
}
