using Neclor.Common.Utils;

namespace Neclor.Common.Extensions;

public static class FloatExtensions {

	private const float ThirdTau = float.Tau / 3;
	private const float HalfPi = float.Pi / 2;
	private const float ThirdPi = float.Pi / 3;

	private const float MinAngle = -float.Pi;
	private const float MaxAngle = float.Pi;

#pragma warning disable CA1034
	extension(float f) {

		public static float ThirdTau => ThirdTau;

		public static float HalfPi => HalfPi;

		public static float ThirdPi => ThirdPi;

		public static float MinAngle => MinAngle;

		public static float MaxAngle => MaxAngle;

		public static bool IsZeroApprox(float value) => MathUtils.IsZeroApprox(value);

		public static float Wrap(float value, float min, float max) => MathUtils.Wrap(value, min, max);

		public static float WrapAngle(float angle) => MathUtils.WrapAngle(angle);

		public static float DecayWeight(float decay, float delta) => MathUtils.DecayWeight(decay, delta);
	}
#pragma warning restore CA1034
}
