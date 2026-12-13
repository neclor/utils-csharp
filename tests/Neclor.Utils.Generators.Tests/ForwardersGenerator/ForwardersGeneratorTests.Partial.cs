using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Neclor.Utils.Generators.Tests.Forwarders;

public partial class ForwardersGeneratorTests {
	private const string MarkedPartOfInterface = "using Neclor.Utils.Annotations;\n[GenerateForwarders]\npublic partial interface IMine { int Value => 0; }";

	private const string OtherMarkedPartOfInterface = "using Neclor.Utils.Annotations;\n[GenerateForwarders]\npublic partial interface IMine { }";

	[Fact]
	public void PartialInterfaceMarkedInTwoFilesIsForwardedOnce() {
		GeneratorDriverRunResult result = RunPartial(MarkedPartOfInterface, OtherMarkedPartOfInterface).GetRunResult();

		Assert.Single(result.GeneratedTrees);
		Assert.Empty(result.Diagnostics);
	}

	[Fact]
	public void PartialInterfaceIsStillForwardedWhenTheFirstMarkIsRemoved() {
		SyntaxTree firstFile = CSharpSyntaxTree.ParseText(MarkedPartOfInterface, _parseOptions, "first.cs");
		SyntaxTree secondFile = CSharpSyntaxTree.ParseText(OtherMarkedPartOfInterface, _parseOptions, "second.cs");

		GeneratorDriver driver = CreateDriver();
		CSharpCompilation compilation = CreateCompilation("").AddSyntaxTrees(firstFile, secondFile);
		driver = driver.RunGenerators(compilation);
		Assert.Single(driver.GetRunResult().GeneratedTrees);

		// Only the first file changes; the second one, now the first to carry the mark, was not edited and must still be picked up.
		SyntaxTree firstWithoutMark = CSharpSyntaxTree.ParseText("public partial interface IMine { int Value => 0; }", _parseOptions, "first.cs");
		GeneratorDriverRunResult result = driver.RunGenerators(compilation.ReplaceSyntaxTree(firstFile, firstWithoutMark)).GetRunResult();

		Assert.Single(result.GeneratedTrees);
		Assert.Empty(result.Diagnostics);
	}

	[Fact]
	public void PartialInterfaceIsStillForwardedWhenTheSecondMarkIsRemoved() {
		SyntaxTree firstFile = CSharpSyntaxTree.ParseText(MarkedPartOfInterface, _parseOptions, "first.cs");
		SyntaxTree secondFile = CSharpSyntaxTree.ParseText(OtherMarkedPartOfInterface, _parseOptions, "second.cs");

		GeneratorDriver driver = CreateDriver();
		CSharpCompilation compilation = CreateCompilation("").AddSyntaxTrees(firstFile, secondFile);
		driver = driver.RunGenerators(compilation);

		SyntaxTree secondWithoutMark = CSharpSyntaxTree.ParseText("public partial interface IMine { }", _parseOptions, "second.cs");
		GeneratorDriverRunResult result = driver.RunGenerators(compilation.ReplaceSyntaxTree(secondFile, secondWithoutMark)).GetRunResult();

		Assert.Single(result.GeneratedTrees);
		Assert.Empty(result.Diagnostics);
	}

	private static GeneratorDriver RunPartial(string first, string second) =>
		CreateDriver().RunGenerators(CreateCompilation("").AddSyntaxTrees(
			CSharpSyntaxTree.ParseText(first, _parseOptions, "first.cs"),
			CSharpSyntaxTree.ParseText(second, _parseOptions, "second.cs")
		));
}
