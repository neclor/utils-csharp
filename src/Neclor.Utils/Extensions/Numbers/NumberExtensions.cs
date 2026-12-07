using System.Numerics;

namespace Neclor.Utils;

public static class NumberExtensions {
	extension<T>(T) where T : INumber<T> {
		public static T Wrap(T value, T min, T max) {
			T range = max - min;
			if (range == T.Zero) return min;

			T r = (value - min) % range;
			if (r < T.Zero) r += range;
			return min + r;
		}
	}
}
