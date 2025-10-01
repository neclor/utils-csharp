using System.Globalization;

namespace Neclor.Commons.Utils;

public static class Memoizer {

	private const int MaxEntriesPerMethod = 128;

	private static readonly Dictionary<Delegate, LimitedDict<string, object?>> _methodsMap = [];

	public static T Call<T>(Delegate func, params object?[] args) {
		ArgumentNullException.ThrowIfNull(func, nameof(func));

		if (!_methodsMap.TryGetValue(func, out LimitedDict<string, object?>? argumentsMap)) _methodsMap[func] = argumentsMap = new(MaxEntriesPerMethod);

		string key = GetArgumentsString(args);

		if (!argumentsMap.TryGetValue(key, out object? value)) {
			value = func.DynamicInvoke(args);
			argumentsMap.TryAdd(key, value);
		}

		if (value is T valueT) return valueT;

		throw new InvalidCastException($"Cannot cast result to type {typeof(T).FullName}");
	}

	private static string GetArgumentsString(object?[] args) => string.Join(",", args.Select(arg => arg?.GetHashCode().ToString(CultureInfo.InvariantCulture) ?? "null"));

	public static void Remove(Delegate func) => _methodsMap.Remove(func);

	public static void Clear() => _methodsMap.Clear();
}
