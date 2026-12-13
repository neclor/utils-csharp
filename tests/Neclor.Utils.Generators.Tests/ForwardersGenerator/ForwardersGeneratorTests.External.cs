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

	[Fact]
	public void IgnoresAssemblyAttributeWithoutInterface() {
		GeneratorDriverRunResult result = RunExternal("""
			using Neclor.Utils.Annotations;

			[assembly: ForwardersFor(typeof(string))]
			""");

		Assert.Empty(result.GeneratedTrees);
		Assert.Empty(result.Diagnostics);
	}

	[Fact]
	public void GeneratedForwardersForInterfaceNamedInAssemblyAttributeCompile() {
		CompileResult result = Compile("""
			using Neclor.Utils.Annotations;

			[assembly: ForwardersFor(typeof(System.IDisposable))]
			[assembly: ForwardersFor(typeof(System.IComparable<>))]
			[assembly: ForwardersFor(typeof(System.Collections.Generic.IList<>))]
			[assembly: ForwardersFor(typeof(System.Collections.Generic.IDictionary<,>))]
			""");

		Assert.Contains("IComparable", result.Generated, StringComparison.Ordinal);
		Assert.Contains("this[", result.Generated, StringComparison.Ordinal);
		AssertNoDiagnostics(result.InGenerated);
	}

	private static GeneratorDriverRunResult RunExternal(string source) => CSharpGeneratorDriver
		.Create([new ExternalForwardersGenerator().AsSourceGenerator()], parseOptions: _parseOptions)
		.RunGenerators(CreateCompilation(source))
		.GetRunResult();
}
