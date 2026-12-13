using Xunit;

namespace Neclor.Utils.Generators.Tests.Forwarders;

public partial class ForwardersGeneratorTests {
	[Fact]
	public void FileLocalInterfaceHasNothingToForward() {
		CompileResult result = Compile("""
			using Neclor.Utils.Annotations;

			[GenerateForwarders]
			file interface IHidden { int Value => 0; }
			""");

		// The generated file cannot name a file-local type, so it is reported instead of generating code that does not compile.
		AssertNoDiagnostics(result.InGenerated);
		Assert.Equal(["NRFWDGEN002"], result.InSource.Select(static d => d.Id));
	}

	[Fact]
	public void ForwardersOfAnInterfaceNamedInAssemblyAttributeAreInternal() {
		CompileResult result = Compile("""
			using Neclor.Utils.Annotations;

			[assembly: ForwardersFor(typeof(System.IDisposable))]
			""");

		// They are for this assembly only; a public class in System would be part of its API and clash with the same class of another assembly.
		AssertNoDiagnostics(result.InGenerated);
		// The name of the assembly is part of the class name, so the same interface forwarded by another assembly gives another class.
		Assert.Matches(@"internal static partial class IDisposable_0ForwardersExtensions_\w+", result.Generated);
		Assert.DoesNotContain("public static partial class", result.Generated, StringComparison.Ordinal);
	}

	[Fact]
	public void ForwardersOfAnInterfaceInAnObsoleteTypeAreObsoleteToo() {
		CompileResult result = Compile("""
			using Neclor.Utils.Annotations;

			[System.Obsolete("use another", true)]
			public class Outer {
				[GenerateForwarders]
				public interface IInner { int Value => 0; }
			}
			""");

		AssertNoDiagnostics(result.InGenerated);
	}
}