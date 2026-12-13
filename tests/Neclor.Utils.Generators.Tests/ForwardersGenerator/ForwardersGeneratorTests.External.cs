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
		Assert.Equal("NRFWDGEN005", diagnostic.Id);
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
	public void IgnoresAndReportsAnInterfaceNamedTwice() {
		GeneratorDriverRunResult result = RunExternal("""
			using Neclor.Utils.Annotations;

			[assembly: ForwardersFor(typeof(System.IDisposable))]
			[assembly: ForwardersFor(typeof(System.IDisposable))]
			""");

		Assert.Single(result.GeneratedTrees);
		Diagnostic warning = Assert.Single(result.Diagnostics);
		Assert.Equal("NRFWDGEN004", warning.Id);
		Assert.Equal(DiagnosticSeverity.Warning, warning.Severity);
	}

	[Fact]
	public void GenericVariantsOfOneInterfaceCountAsNamedTwice() {
		GeneratorDriverRunResult result = RunExternal("""
			using Neclor.Utils.Annotations;

			[assembly: ForwardersFor(typeof(System.Collections.Generic.IList<>))]
			[assembly: ForwardersFor(typeof(System.Collections.Generic.IList<int>))]
			""");

		Assert.Single(result.GeneratedTrees);
		Assert.Equal(["NRFWDGEN004"], result.Diagnostics.Select(static d => d.Id));
	}

	[Fact]
	public void FindsAnInterfaceNamedTwiceInAnotherFileAndUsesTheFirstOneAgainWhenItIsRemoved() {
		const string Naming = "using Neclor.Utils.Annotations;\n[assembly: ForwardersFor(typeof(System.IDisposable))]";

		SyntaxTree firstFile = CSharpSyntaxTree.ParseText(Naming, _parseOptions, "first.cs");
		SyntaxTree secondFile = CSharpSyntaxTree.ParseText(Naming, _parseOptions, "second.cs");

		GeneratorDriver driver = CSharpGeneratorDriver.Create([new ExternalForwardersGenerator().AsSourceGenerator()], parseOptions: _parseOptions);
		CSharpCompilation compilation = CreateCompilation("").AddSyntaxTrees(firstFile, secondFile);

		driver = driver.RunGenerators(compilation);
		GeneratorDriverRunResult result = driver.GetRunResult();
		Assert.Single(result.GeneratedTrees);
		Diagnostic warning = Assert.Single(result.Diagnostics);
		Assert.Equal("NRFWDGEN004", warning.Id);
		Assert.Equal("second.cs", warning.Location.GetLineSpan().Path);

		// The first file stops naming it: the second one is now the first, and without being edited itself it must still be picked up.
		compilation = compilation.ReplaceSyntaxTree(firstFile, CSharpSyntaxTree.ParseText("", _parseOptions, "first.cs"));
		result = driver.RunGenerators(compilation).GetRunResult();

		Assert.Single(result.GeneratedTrees);
		Assert.Empty(result.Diagnostics);
	}

	[Fact]
	public void InterfaceWithGenerateForwardersIgnoresEveryForwardersFor() {
		CompileResult result = Compile("""
			using Neclor.Utils.Annotations;

			[assembly: ForwardersFor(typeof(IMine))]
			[assembly: ForwardersFor(typeof(IMine))]

			[GenerateForwarders]
			public interface IMine { int Value => 0; }
			""");

		// Both are redundant because of [GenerateForwarders], so each says so; neither is a repeat of the other, and the interface is forwarded once.
		AssertNoDiagnostics(result.InGenerated);
		Assert.Equal(["NRFWDGEN003", "NRFWDGEN003"], result.InSource.Select(static d => d.Id));
		Assert.Single(result.Generated.Split("partial class", StringSplitOptions.None).Skip(1));
	}

	[Fact]
	public void RepeatedGenerateForwardersDoesNotGenerateTwice() {
		CompileResult result = Compile("""
			using Neclor.Utils.Annotations;

			[GenerateForwarders]
			public partial interface IMine { int Value => 0; }

			[GenerateForwarders]
			public partial interface IMine { }
			""");

		// The compiler already reports the repeat (CS0579); the generator adds neither a second file nor a warning of its own.
		Assert.Single(result.Generated.Split("partial class", StringSplitOptions.None).Skip(1));
		Assert.Equal(["CS0579"], result.InSource.Select(static d => d.Id));
	}

	private static GeneratorDriverRunResult RunExternal(string source) => CSharpGeneratorDriver
		.Create([new ExternalForwardersGenerator().AsSourceGenerator()], parseOptions: _parseOptions)
		.RunGenerators(CreateCompilation(source))
		.GetRunResult();
}
