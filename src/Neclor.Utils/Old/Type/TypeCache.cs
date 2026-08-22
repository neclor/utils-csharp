using Neclor.Utils;

namespace Neclor.Common.Extensions;

public static class TypeCache {
	private static readonly Dictionary<Type, TypeCacheEntry> _typeCache = [];

	public static IReadOnlyList<Type> GetInterfaces(Type type) {
		ArgumentNullException.ThrowIfNull(type);

		if (!_typeCache.TryGetValue(type, out TypeCacheEntry? entry)) _typeCache[type] = entry = new();
		entry.Interfaces ??= type.GetInterfaces();

		return entry.Interfaces;
	}

	public static IReadOnlyList<Type> GetInterfaces<T>() => GetInterfaces(typeof(T));

	public static IReadOnlyList<Type> GetBaseTypes(Type type) {
		ArgumentNullException.ThrowIfNull(type);

		if (!_typeCache.TryGetValue(type, out TypeCacheEntry? entry)) _typeCache[type] = entry = new();
		entry.BaseTypes ??= type.GetBaseTypes();

		return entry.BaseTypes;
	}

	public static IReadOnlyList<Type> GetBaseTypes<T>() => GetBaseTypes(typeof(T));

	public static IReadOnlyList<Type> GetAllTypes(Type type) {
		ArgumentNullException.ThrowIfNull(type);

		if (!_typeCache.TryGetValue(type, out TypeCacheEntry? entry)) _typeCache[type] = entry = new();
		entry.AllTypes ??= type.GetAllTypes();

		return entry.AllTypes;
	}

	public static IReadOnlyList<Type> GetAllTypes<T>() => GetAllTypes(typeof(T));

	private sealed class TypeCacheEntry {
		public Type[]? Interfaces;
		public Type[]? BaseTypes;
		public Type[]? AllTypes;
	}
}
