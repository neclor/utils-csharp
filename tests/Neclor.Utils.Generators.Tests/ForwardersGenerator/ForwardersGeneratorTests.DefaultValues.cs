using Xunit;

namespace Neclor.Utils.Generators.Tests.Forwarders;

public partial class ForwardersGeneratorTests {
	private const string DefaultValuesSource = """
		using Neclor.Utils.Annotations;

		namespace TestNamespace;

		public enum Color { Red = 1, Green = 2 }

		public enum Keyword { @class }

		[GenerateForwarders]
		public interface IDefaults {
			void Method(PARAMETER) { }
		}
		""";

	[Theory]
	[InlineData("int x = 5", "int x = 5")]
	[InlineData("int x = int.MinValue", "int x = -2147483648")]
	[InlineData("uint x = uint.MaxValue", "uint x = 4294967295")]
	[InlineData("long x = long.MinValue", "long x = -9223372036854775808")]
	[InlineData("ulong x = ulong.MaxValue", "ulong x = 18446744073709551615")]
	[InlineData("bool x = true", "bool x = true")]
	[InlineData("char x = '\\''", "char x = '\\''")]
	[InlineData("string x = \"a\\n\\\"b\"", "string x = \"a\\n\\\"b\"")]
	public void WritesDefaultValuesOfSimpleTypes(string parameter, string expected) => AssertDefaultValue(parameter, expected);

	[Theory]
	[InlineData("float x = 1.5f", "float x = 1.5F")]
	[InlineData("float x = -2", "float x = -2F")]
	[InlineData("float x = float.MaxValue", "float x = 3.4028235E+38F")]
	[InlineData("float? x = 1.5f", "float? x = 1.5F")]
	[InlineData("float x = float.NaN", "float x = float.NaN")]
	[InlineData("float x = float.PositiveInfinity", "float x = float.PositiveInfinity")]
	[InlineData("float x = float.NegativeInfinity", "float x = float.NegativeInfinity")]
	[InlineData("double x = 1.5", "double x = 1.5")]
	[InlineData("double x = double.MinValue", "double x = -1.7976931348623157E+308")]
	[InlineData("double x = double.NaN", "double x = double.NaN")]
	[InlineData("double x = double.PositiveInfinity", "double x = double.PositiveInfinity")]
	[InlineData("double x = double.NegativeInfinity", "double x = double.NegativeInfinity")]
	[InlineData("decimal x = 1.5m", "decimal x = 1.5M")]
	[InlineData("decimal? x = -0.1m", "decimal? x = -0.1M")]
	public void WritesDefaultValuesOfFractionalTypes(string parameter, string expected) => AssertDefaultValue(parameter, expected);

	[Theory]
	[InlineData("string? x = null", "string? x = default")]
	[InlineData("int? x = null", "int? x = default")]
	[InlineData("System.Guid x = default", "global::System.Guid x = default")]
	[InlineData("System.DateTime? x = default", "global::System.DateTime? x = default")]
	public void WritesEmptyDefaultValues(string parameter, string expected) => AssertDefaultValue(parameter, expected);

	[Theory]
	[InlineData("Color x = Color.Green", "global::TestNamespace.Color x = global::TestNamespace.Color.Green")]
	[InlineData("Color? x = Color.Red", "global::TestNamespace.Color? x = global::TestNamespace.Color.Red")]
	[InlineData("Color x = (Color)7", "global::TestNamespace.Color x = (global::TestNamespace.Color)(7)")]
	[InlineData("Color x = (Color)(-1)", "global::TestNamespace.Color x = (global::TestNamespace.Color)(-1)")]
	[InlineData("Keyword x = Keyword.@class", "global::TestNamespace.Keyword x = global::TestNamespace.Keyword.@class")]
	public void WritesDefaultValuesOfEnums(string parameter, string expected) => AssertDefaultValue(parameter, expected);

	// GenerateAndCompile also fails when the generated default value does not compile.
	private static void AssertDefaultValue(string parameter, string expected) {
		string generated = GenerateAndCompile(DefaultValuesSource.Replace("PARAMETER", parameter, StringComparison.Ordinal));

		Assert.Contains($"Method({expected})", generated, StringComparison.Ordinal);
	}
}
