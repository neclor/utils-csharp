using System.Numerics;

namespace Neclor.Utils;

public static class FloatingPointExtensions {
	extension<T>(T) where T : IFloatingPointConstants<T> {
		public static T HalfPi => FloatingPointConstants<T>.HalfPi;
		public static T ThirdTau => FloatingPointConstants<T>.ThirdTau;
		public static T ThirdPi => FloatingPointConstants<T>.ThirdPi;

		public static T MinAngle => FloatingPointConstants<T>.MinAngle;
		public static T MaxAngle => FloatingPointConstants<T>.MaxAngle;
	}

	extension<T>(T) where T : IFloatingPoint<T> {
		public static T ApproxEpsilon => FloatingPoint<T>.ApproxEpsilon;

		public static bool IsZeroApprox(T value) => IsZeroApprox(value, FloatingPoint<T>.ApproxEpsilon);

		public static bool IsZeroApprox(T value, T epsilon) => T.Abs(value) < epsilon;

		public static bool IsEqualApprox(T a, T b) => IsEqualApprox(a, b, FloatingPoint<T>.ApproxEpsilon);

		public static bool IsEqualApprox(T a, T b, T epsilon) => a == b || T.Abs(a - b) < T.Max(epsilon * T.Abs(T.MaxMagnitude(a, b)), epsilon);

		public static T WrapAngle(T angle) => NumberExtensions.Wrap(angle, FloatingPointConstants<T>.MinAngle, FloatingPointConstants<T>.MaxAngle);
	}

	extension<T>(T) where T : IExponentialFunctions<T> {
		public static T DecayWeight(T decay, T delta) => T.One - T.Exp(-decay * delta);
	}
}

internal static class FloatingPointConstants<T> where T : IFloatingPointConstants<T> {
	public static readonly T HalfPi = T.Tau / T.CreateChecked(2);
	public static readonly T ThirdTau = T.Tau / T.CreateChecked(3);
	public static readonly T ThirdPi = T.Pi / T.CreateChecked(3);

	public static readonly T MinAngle = -T.Pi;
	public static readonly T MaxAngle = T.Pi;
}

internal static class FloatingPoint<T> where T : IFloatingPoint<T> {
	public static readonly T ApproxEpsilon = T.CreateSaturating(1e-05);
}
