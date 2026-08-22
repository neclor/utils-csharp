namespace Neclor.Utils;

public static class TypeExtensions {
#pragma warning disable CA1034
	extension(Type type) {
#pragma warning restore CA1034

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
