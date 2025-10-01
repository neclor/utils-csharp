namespace Neclor.Common.Extensions;

public static class TypeExtensions {

#pragma warning disable CA1034
	extension(Type t) {

		public Type[] GetBaseTypes() {
			List<Type> baseTypes = [];

			Type? type = t.BaseType;

			while (type is not null) {
				baseTypes.Add(type);
				type = type.BaseType;
			}

			return [.. baseTypes];
		}

		public Type[] GetAllTypes() => [.. t.GetInterfaces(), t, .. t.GetBaseTypes()];
	}
#pragma warning restore CA1034
}
