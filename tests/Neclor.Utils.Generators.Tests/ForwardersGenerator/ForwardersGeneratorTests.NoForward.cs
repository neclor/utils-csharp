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

	[Fact]
	public void ForwardedMembersCanBeCalledOnTheClassAndSkippedOnesCannot() {
		CompileResult result = Compile("""
			using Neclor.Utils.Annotations;

			[GenerateForwarders]
			public interface IFoo {
				int ShownMethod() => 1;

				[NoForward]
				int HiddenMethod() => 2;
			}

			public class Impl : IFoo { }

			public static class Use {
				public static int Shown(Impl impl) => impl.ShownMethod();
				public static int Hidden(Impl impl) => impl.HiddenMethod();
			}
			""");

		AssertNoDiagnostics(result.InGenerated);
		Diagnostic error = Assert.Single(result.InSource);
		Assert.Equal("CS1061", error.Id);
		Assert.Contains("HiddenMethod", error.GetMessage(), StringComparison.Ordinal);
	}
}
