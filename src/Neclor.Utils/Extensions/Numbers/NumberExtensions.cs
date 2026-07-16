using System.Numerics;

namespace Neclor.Utils;

public static class NumberExtensions {
#pragma warning disable CA1000, CA1034
	extension<T>(T) where T : INumber<T> {
		public static T Wrap(T value, T min, T max) {
			T range = max - min;
			if (range == T.Zero) return min;

			T r = (value - min) % range;
			if (r < T.Zero) r += range;
			return min + r;
		}
	}

	extension<T>(T) where T : IFloatingPointConstants<T> {
		public static T HalfPi => FloatingPointConstants<T>.HalfPi;
		public static T ThirdTau => FloatingPointConstants<T>.ThirdTau;
		public static T ThirdPi => FloatingPointConstants<T>.ThirdPi;

		public static T MinAngle => FloatingPointConstants<T>.MinAngle;
		public static T MaxAngle => FloatingPointConstants<T>.MaxAngle;
	}

	private static class FloatingPointConstants<T> where T : IFloatingPointConstants<T> {
		public static readonly T HalfPi = T.Tau / T.CreateSaturating(2);
		public static readonly T ThirdTau = T.Tau / T.CreateSaturating(3);
		public static readonly T ThirdPi = T.Pi / T.CreateSaturating(3);

		public static readonly T MinAngle = -T.Pi;
		public static readonly T MaxAngle = T.Pi;
	}

	extension<T>(T) where T : IFloatingPoint<T> {
		public static T ApproxEpsilon => FloatingPoint<T>.ApproxEpsilon;

		public static bool IsZeroApprox(T value) => IsZeroApprox(value, FloatingPoint<T>.ApproxEpsilon);

		public static bool IsZeroApprox(T value, T epsilon) => T.Abs(value) < epsilon;

		public static bool IsEqualApprox(T a, T b) => IsEqualApprox(a, b, FloatingPoint<T>.ApproxEpsilon);

		public static bool IsEqualApprox(T a, T b, T epsilon) => a == b || T.Abs(a - b) < T.Max(epsilon * T.Abs(T.MaxMagnitude(a, b)), epsilon);

		public static T WrapAngle(T angle) => Wrap(angle, FloatingPointConstants<T>.MinAngle, FloatingPointConstants<T>.MaxAngle);
	}

	private static class FloatingPoint<T> where T : IFloatingPoint<T> {
		public static readonly T ApproxEpsilon = T.CreateSaturating(1e-05);
	}

	extension<T>(T) where T : IExponentialFunctions<T> {
		public static T DecayWeight(T decay, T delta) => T.One - T.Exp(-decay * delta);
	}

#pragma warning restore CA1000, CA1034
}
