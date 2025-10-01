using System.Numerics;

namespace Neclor.Common.Utils;

public static class MathUtils {

	public const double ThirdTau = double.Tau / 3;
	public const double HalfPi = double.Pi / 2;
	public const double ThirdPi = double.Pi / 3;

	public const double MinAngle = -double.Pi;
	public const double MaxAngle = double.Pi;

	public const double Epsilon = 1e-06;

	public static bool IsZeroApprox<T>(T value, T epsilon) where T : IFloatingPoint<T> => T.Abs(value) < epsilon;

	public static bool IsZeroApprox<T>(T value) where T : IFloatingPoint<T> => IsZeroApprox(value, Constants<T>.Epsilon);

	public static int Wrap(int value, int min, int max) {
		int num = max - min;
		return num == 0 ? min : min + ((value - min) % num + num) % num;
	}

	public static T Wrap<T>(T value, T min, T max) where T : IFloatingPoint<T> {
		T num = max - min;
		return IsZeroApprox(num) ? min : min + ((value - min) % num + num) % num;
	}

	public static T WrapAngle<T>(T angle) where T : IFloatingPoint<T> => Wrap(angle, Constants<T>.MinAngle, Constants<T>.MaxAngle);

	public static T DecayWeight<T>(T decay, T delta) where T : IFloatingPointIeee754<T> => T.One - T.Exp(-decay * delta);

	private static class Constants<T> where T : IFloatingPoint<T> {

		public static readonly T MinAngle = T.CreateSaturating(MathUtils.MinAngle);
		public static readonly T MaxAngle = T.CreateSaturating(MathUtils.MaxAngle);

		public static readonly T Epsilon = T.CreateSaturating(MathUtils.Epsilon);
	}
}
