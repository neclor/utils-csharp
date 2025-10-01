namespace Neclor.Common.Extensions;

public static class TypeCache {

	private static readonly Dictionary<Type, TypeCacheEntry> _typeCache = [];

	public static IReadOnlyList<Type> GetInterfaces(Type type) {
		ArgumentNullException.ThrowIfNull(type);

		if (!_typeCache.TryGetValue(type, out TypeCacheEntry? entry)) _typeCache[type] = entry = new();
		entry.interfaces ??= type.GetInterfaces();

		return entry.interfaces;
	}

	public static IReadOnlyList<Type> GetInterfaces<T>() => GetInterfaces(typeof(T));

	public static IReadOnlyList<Type> GetBaseTypes(Type type) {
		ArgumentNullException.ThrowIfNull(type);

		if (!_typeCache.TryGetValue(type, out TypeCacheEntry? entry)) _typeCache[type] = entry = new();
		entry.baseTypes ??= type.GetBaseTypes();

		return entry.baseTypes;
	}

	public static IReadOnlyList<Type> GetBaseTypes<T>() => GetBaseTypes(typeof(T));

	public static IReadOnlyList<Type> GetAllTypes(Type type) {
		ArgumentNullException.ThrowIfNull(type);

		if (!_typeCache.TryGetValue(type, out TypeCacheEntry? entry)) _typeCache[type] = entry = new();
		entry.allTypes ??= type.GetAllTypes();

		return entry.allTypes;
	}

	public static IReadOnlyList<Type> GetAllTypes<T>() => GetAllTypes(typeof(T));

	private class TypeCacheEntry {
		public Type[]? interfaces;
		public Type[]? baseTypes;
		public Type[]? allTypes;
	}
}
