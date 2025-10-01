using System.Collections.Concurrent;
using System.Globalization;

namespace Neclor.Commons.Utils;

public static class ConcurrentMemoizer {

	private const int MaxEntriesPerMethod = 128;

	private static readonly ConcurrentDictionary<Delegate, LimitedConcurrentDict<string, object?>> _methodsMap = [];

	public static T Call<T>(Delegate func, params object?[] args) {
		ArgumentNullException.ThrowIfNull(func, nameof(func));

		LimitedConcurrentDict<string, object?> argumentsMap = _methodsMap.GetOrAdd(func, _ => new(MaxEntriesPerMethod));

		string key = GetArgumentsString(args);

		object? value = argumentsMap.GetOrAdd(key, _ => func.DynamicInvoke(args));

		if (value is T valueT) return valueT;

		throw new InvalidCastException($"Cannot cast result to type {typeof(T).FullName}");
	}

	private static string GetArgumentsString(object?[] args) => string.Join(",", args.Select(arg => arg?.GetHashCode().ToString(CultureInfo.InvariantCulture) ?? "null"));

	public static void Remove(Delegate func) => _methodsMap.TryRemove(func, out _);

	public static void Clear() => _methodsMap.Clear();
}
