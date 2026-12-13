using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Neclor.Utils.Annotations;
using Neclor.Utils.Generators.Forwarders;
using Xunit;

namespace Neclor.Utils.Generators.Tests.Forwarders;

#pragma warning disable CA1515
public partial class ForwardersGeneratorTests {
#pragma warning restore CA1515

	private static readonly CSharpParseOptions _parseOptions = new((LanguageVersion)1500);

	[Fact]
	public void ReusesOriginalSignatureTextAcrossPartialDeclarations() {
		CSharpGeneratorDriver driver = CreateDriver();

		GeneratorDriverRunResult runResult = driver.RunGenerators(CreateCompilation(InterfaceText)).GetRunResult();

		SyntaxTree generatedFileSyntax = runResult.GeneratedTrees.Single(static t => t.FilePath.EndsWith("ForwardersExtensions.g.cs", StringComparison.Ordinal));

		Assert.Equal(
			NormalizeGeneratedText(ExpectedPartialGeneratedText),
			NormalizeGeneratedText(generatedFileSyntax.GetText().ToString()),
			ignoreLineEndingDifferences: true
		);

		Assert.Empty(runResult.Diagnostics);
	}

	private static readonly MetadataReference[] _references = [
		MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
		MetadataReference.CreateFromFile(Path.Combine(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "System.Runtime.dll")), // Facades: the attribute's `Type` parameter and base class resolve through them.
		MetadataReference.CreateFromFile(Path.Combine(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "netstandard.dll")),
		MetadataReference.CreateFromFile(Path.Combine(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "System.Linq.Expressions.dll")), // Holds DynamicAttribute.
		MetadataReference.CreateFromFile(typeof(GenerateForwardersAttribute).Assembly.Location)
	];

	private static CSharpCompilation CreateCompilation(string source) => CSharpCompilation.Create(
		nameof(ForwardersGeneratorTests),
		[CSharpSyntaxTree.ParseText(source, _parseOptions)],
		_references
	);

	private static CSharpGeneratorDriver CreateDriver() => CSharpGeneratorDriver.Create(
		[new ForwardersGenerator().AsSourceGenerator()],
		parseOptions: _parseOptions
	);

	private static string NormalizeGeneratedText(string source) => CSharpSyntaxTree.ParseText(source, _parseOptions).GetRoot().NormalizeWhitespace().ToFullString();
}
