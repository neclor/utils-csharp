using Microsoft.CodeAnalysis;
using Xunit;

namespace Neclor.Utils.Generators.Tests.Forwarders;

public partial class ForwardersGeneratorTests {
	[Fact]
	public void SkipsMembersMarkedWithNoForward() {
		GeneratorDriverRunResult result = CreateDriver().RunGenerators(CreateCompilation("""
			using Neclor.Utils.Annotations;

			[GenerateForwarders]
			public interface IFoo {
				int Shown => 0;

				[NoForward]
				int HiddenProperty => 0;

				[NoForward]
				int HiddenMethod() => 0;

				int ShownMethod() => 0;
			}
			""")).GetRunResult();

		string text = result.GeneratedTrees.Single().GetText().ToString();

		Assert.Contains("Shown", text, StringComparison.Ordinal);
		Assert.Contains("ShownMethod", text, StringComparison.Ordinal);
		Assert.DoesNotContain("Hidden", text, StringComparison.Ordinal);
		Assert.Empty(result.Diagnostics);
	}
}
