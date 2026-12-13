using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Neclor.Utils.Generators.Forwarders;
using Xunit;

namespace Neclor.Utils.Generators.Tests.Forwarders;

public partial class ForwardersGeneratorTests {
	[Fact]
	public void GeneratesForwardersForInterfaceNamedInAssemblyAttribute() {
		GeneratorDriverRunResult result = RunExternal("""
			using Neclor.Utils.Annotations;

			[assembly: ForwardersFor(typeof(System.IDisposable))]
			""");

		SyntaxTree tree = result.GeneratedTrees.Single(static t => t.FilePath.EndsWith("IDisposable`0ForwardersExtensions.g.cs", StringComparison.Ordinal));
		string text = tree.GetText().ToString();

		Assert.Contains("namespace System;", text, StringComparison.Ordinal);
		Assert.Contains("void Dispose()", text, StringComparison.Ordinal);
		Assert.Empty(result.Diagnostics);
	}

	[Fact]
	public void GeneratesForwardersForOpenGenericInterfaceNamedInAssemblyAttribute() {
		GeneratorDriverRunResult result = RunExternal("""
			using Neclor.Utils.Annotations;

			[assembly: ForwardersFor(typeof(System.Collections.Generic.IList<>))]
			""");

		string text = result.GeneratedTrees.Single().GetText().ToString();

		Assert.Contains("extension<T>(global::System.Collections.Generic.IList<T>", text, StringComparison.Ordinal);
		Assert.Contains("IndexOf(", text, StringComparison.Ordinal);
		Assert.Empty(result.Diagnostics);
	}

	[Theory]
	[InlineData("typeof(string)", "string")]
	[InlineData("typeof(int[])", "int[]")]
	public void ReportsAssemblyAttributeWithoutInterface(string argument, string display) {
		GeneratorDriverRunResult result = RunExternal($$"""
			using Neclor.Utils.Annotations;

			[assembly: ForwardersFor({{argument}})]
			""");

		Assert.Empty(result.GeneratedTrees);
		Diagnostic diagnostic = Assert.Single(result.Diagnostics);
		Assert.Equal("NRFWDGEN001", diagnostic.Id);
		Assert.Contains($"'{display}'", diagnostic.GetMessage(), StringComparison.Ordinal);
		Assert.Equal(3, diagnostic.Location.GetLineSpan().StartLinePosition.Line + 1);
	}

	[Fact]
	public void ReportsInterfaceWithNothingToForward() {
		GeneratorDriverRunResult result = RunExternal("""
			using Neclor.Utils.Annotations;

			[assembly: ForwardersFor(typeof(System.Collections.IEnumerable))]
			[assembly: ForwardersFor(typeof(Empty))]

			public interface Empty { }
			""");

		// IEnumerable only has GetEnumerator, which is forwarded; Empty has nothing.
		Diagnostic diagnostic = Assert.Single(result.Diagnostics);
		Assert.Equal("NRFWDGEN002", diagnostic.Id);
		Assert.Contains("Empty", diagnostic.GetMessage(), StringComparison.Ordinal);
	}

	[Fact]
	public void ReportsMembersThatCannotBeForwarded() {
		GeneratorDriverRunResult result = RunExternal("""
			using Neclor.Utils.Annotations;

			[assembly: ForwardersFor(typeof(IWithEvent))]

			public interface IWithEvent {
				int Value => 0;

				event System.EventHandler Changed;
			}
			""");

		// The event is skipped, the property is still forwarded.
		Diagnostic diagnostic = Assert.Single(result.Diagnostics);
		Assert.Equal("NRFWDGEN004", diagnostic.Id);
		Assert.Contains("Changed", diagnostic.GetMessage(), StringComparison.Ordinal);
		Assert.Single(result.GeneratedTrees);
	}

	[Fact]
	public void ReportsInterfaceThatIsAlreadyMarked() {
		CompileResult result = Compile("""
			using Neclor.Utils.Annotations;

			[assembly: ForwardersFor(typeof(IMine))]

			[GenerateForwarders]
			public interface IMine { int Value => 0; }
			""");

		// The interface is forwarded once, by its own attribute; a second class with the same name would not compile.
		AssertNoDiagnostics(result.InGenerated);
		Assert.Equal(["NRFWDGEN003"], result.InSource.Select(static d => d.Id));
		Assert.Single(result.Generated.Split("partial class", StringSplitOptions.None).Skip(1));
	}

	[Fact]
	public void ReportsAnErrorWhenTheSameInterfaceIsNamedTwice() {
		CompileResult result = Compile("""
			using Neclor.Utils.Annotations;

			[assembly: ForwardersFor(typeof(System.IDisposable))]
			[assembly: ForwardersFor(typeof(System.IDisposable))]
			""");

		// A repeat is a mistake of the author, as with any generator: the compiler reports that the generator failed, because the second file has the same name.
		Diagnostic error = Assert.Single(result.InSource);
		Assert.Equal("CS8785", error.Id);
		Assert.Contains("must be unique", error.GetMessage(), StringComparison.Ordinal);
	}

	private static GeneratorDriverRunResult RunExternal(string source) => CSharpGeneratorDriver
		.Create([new ExternalForwardersGenerator().AsSourceGenerator()], parseOptions: _parseOptions)
		.RunGenerators(CreateCompilation(source))
		.GetRunResult();
}
