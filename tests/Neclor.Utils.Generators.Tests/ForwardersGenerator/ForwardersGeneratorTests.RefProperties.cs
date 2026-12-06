using Xunit;

namespace Neclor.Utils.Generators.Tests.Forwarders;

public partial class ForwardersGeneratorTests {
	private const string RefPropertiesSource = """
		using Neclor.Utils.Annotations;

		namespace TestNamespace;

		[GenerateForwarders]
		public interface IBuffer {
			int[] Items { get; }

			ref int First => ref Items[0];

			ref readonly int Last => ref Items[^1];
		}
		""";

	[Fact]
	public void ForwardsRefPropertiesByReference() {
		string generated = GenerateAndCompile(RefPropertiesSource);

		Assert.Contains("public ref int First", generated, StringComparison.Ordinal);
		Assert.Contains("get => ref instance_.First;", generated, StringComparison.Ordinal);
		Assert.Contains("public ref readonly int Last", generated, StringComparison.Ordinal);
		Assert.Contains("get => ref instance_.Last;", generated, StringComparison.Ordinal);
		Assert.DoesNotContain("set =>", generated, StringComparison.Ordinal);
	}
}
