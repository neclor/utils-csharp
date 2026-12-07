namespace Neclor.Utils;

public static class TypeExtensions {
	extension(Type type) {
		public Type[] GetAllTypes() => [type, .. type.GetBaseTypes(), .. type.GetInterfaces()];

		public Type[] GetBaseTypes() {
			List<Type> baseTypes = [];

			for (Type? baseType = type.BaseType; baseType is not null; baseType = baseType.BaseType) {
				baseTypes.Add(baseType);
			}

			return [.. baseTypes];
		}
	}
}
