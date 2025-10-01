using Neclor.Common.Utils;

namespace Neclor.Common.Extensions;

public static class DoubleExtensions {

	private const double ThirdTau = double.Tau / 3;
	private const double HalfPi = double.Pi / 2;
	private const double ThirdPi = double.Pi / 3;

	private const double MinAngle = -double.Pi;
	private const double MaxAngle = double.Pi;

#pragma warning disable CA1034
	extension(double d) {

		public static double ThirdTau => ThirdTau;

		public static double HalfPi => HalfPi;

		public static double ThirdPi => ThirdPi;

		public static double MinAngle => MinAngle;

		public static double MaxAngle => MaxAngle;

		public static bool IsZeroApprox(double value) => MathUtils.IsZeroApprox(value);

		public static double Wrap(double value, double min, double max) => MathUtils.Wrap(value, min, max);

		public static double WrapAngle(double angle) => MathUtils.WrapAngle(angle);

		public static double DecayWeight(double decay, double delta) => MathUtils.DecayWeight(decay, delta);
	}
#pragma warning restore CA1034
}
