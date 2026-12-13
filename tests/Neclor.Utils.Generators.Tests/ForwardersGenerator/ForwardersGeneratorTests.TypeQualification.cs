using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Neclor.Utils.Generators.Tests.Forwarders;

public partial class ForwardersGeneratorTests {
	private const string NestedTypesSource = """
		using System.Collections.Generic;
		using Neclor.Utils.Annotations;

		namespace TestNamespace;

		public class Outer<T> {
			public class Other { }

			[GenerateForwarders]
			public interface IInner<U> where U : Other {
				Other Property => new();

				Other Get(Other value, List<Other> values, Other? optional = null) => value;
			}
		}
		""";

	// No namespace, an alias and a name that is only valid through the usings of the original file.
	private const string AliasesSource = """
		using Alias = System.Collections.Generic.List<int>;
		using System.Text;
		using Neclor.Utils.Annotations;

		public class Plain { }

		[GenerateForwarders]
		public interface IThing {
			Alias Items(Plain plain, StringBuilder? builder = null, string? text = "x") => new();
		}
		""";

	[Fact]
	public void QualifiesNestedTypesReferencedByShortName() {
		string generated = GenerateAndCompile(NestedTypesSource);

		Assert.Contains("Outer_1_IInner_1ForwardersExtensions", generated, StringComparison.Ordinal);
		Assert.Contains("global::TestNamespace.Outer<T>.Other", generated, StringComparison.Ordinal);
		Assert.Contains("global::System.Collections.Generic.List<", generated, StringComparison.Ordinal);
	}

	[Fact]
	public void QualifiesAliasesAndTypesFromUsings() {
		string generated = GenerateAndCompile(AliasesSource);

		Assert.Contains("global::System.Collections.Generic.List<int>", generated, StringComparison.Ordinal);
		Assert.Contains("global::Plain", generated, StringComparison.Ordinal);
		Assert.Contains("global::System.Text.StringBuilder", generated, StringComparison.Ordinal);
		Assert.DoesNotContain("using System.Text", generated, StringComparison.Ordinal);
	}

	// Runs the generator, checks that the result compiles together with the source and returns the generated text.
	private static string GenerateAndCompile(string source) {
		CSharpCompilation compilation = CreateCompilation(source)
			.WithOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
			.AddReferences(MetadataReference.CreateFromFile(Assembly.Load("netstandard").Location), MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location));

		CreateDriver().RunGeneratorsAndUpdateCompilation(compilation, out Compilation updated, out _);

		// CS8192: the tests use an artificial language version (1500) the compiler does not know; unrelated to the generated code.
		Assert.Empty(updated.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error && d.Id != "CS8192"));

		return updated.SyntaxTrees.Single(static t => t.FilePath.EndsWith("ForwardersExtensions.g.cs", StringComparison.Ordinal)).GetText().ToString();
	}
}
