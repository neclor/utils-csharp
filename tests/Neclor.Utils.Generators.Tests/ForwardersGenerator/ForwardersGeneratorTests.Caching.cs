using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Runtime.CompilerServices;
using Neclor.Utils.Generators.Forwarders;
using Xunit;

namespace Neclor.Utils.Generators.Tests.Forwarders;

public partial class ForwardersGeneratorTests {
	private const string CachingSource = """
		using Neclor.Utils.Annotations;

		namespace TestNamespace;

		[GenerateForwarders]
		public interface ICached {
			int Method(int value) => value;

			int Property => 0;

			int this[int index] => index;
		}
		""";

	[Fact]
	public void DoesNotGenerateAgainWhenInterfaceIsTheSame() {
		IncrementalStepRunReason reason = RunTwice(CachingSource, CachingSource + "\npublic class Unrelated { }");

		Assert.Equal(IncrementalStepRunReason.Cached, reason);
	}

	[Fact]
	public void DoesNotGenerateAgainWhenTheInterfaceOnlyMoves() {
		// The position is only part of the diagnostics, which go through their own output.
		IncrementalStepRunReason reason = RunTwice(CachingSource, "\n\n// moved\n" + CachingSource);

		Assert.Equal(IncrementalStepRunReason.Cached, reason);
	}

	[Theory]
	[InlineData("int Method(int value)", "int Method(int other)")]
	[InlineData("int Property", "long Property")]
	public void GeneratesAgainWhenMemberChanges(string oldText, string newText) {
		IncrementalStepRunReason reason = RunTwice(CachingSource, CachingSource.Replace(oldText, newText, StringComparison.Ordinal));

		Assert.Equal(IncrementalStepRunReason.Modified, reason);
	}

	// Runs the same driver for two versions of the source and returns what happened to the output the second time.
	private static IncrementalStepRunReason RunTwice(string first, string second) {
		GeneratorDriver driver = CSharpGeneratorDriver.Create(
			[new ForwardersGenerator().AsSourceGenerator()],
			parseOptions: _parseOptions,
			driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true)
		);

		CSharpCompilation compilation = CreateCompilation(first);
		driver = driver.RunGenerators(compilation);
		driver = driver.RunGenerators(compilation.ReplaceSyntaxTree(compilation.SyntaxTrees[0], CSharpSyntaxTree.ParseText(second, _parseOptions)));

		// Only the output that adds the file: the one that reports the language version adds nothing.
		return driver.GetRunResult().Results.Single().TrackedOutputSteps.Values
			.SelectMany(static steps => steps)
			.SelectMany(static step => step.Outputs)
			.Single(static output => output.Value is ITuple { Length: > 0 } tuple && tuple[0] is System.Collections.IEnumerable sources && sources.Cast<object>().Any())
			.Reason;
	}
}
