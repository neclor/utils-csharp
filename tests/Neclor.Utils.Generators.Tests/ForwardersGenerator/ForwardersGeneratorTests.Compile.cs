using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Neclor.Utils.Generators.Forwarders;
using Xunit;

namespace Neclor.Utils.Generators.Tests.Forwarders;

public partial class ForwardersGeneratorTests {
	private static readonly CSharpParseOptions _compileParseOptions = new(LanguageVersion.Preview);

	/// <summary>The result of compiling a source together with everything the generators produced for it.</summary>
	/// <param name="Generated">The text of all generated files.</param>
	/// <param name="InGenerated">Warnings and errors reported inside the generated files.</param>
	/// <param name="InSource">Warnings and errors reported inside the compiled source, for example at the call sites.</param>
	/// <param name="Compilation">The compilation including the generated files, for semantic checks.</param>
	private sealed record CompileResult(string Generated, ImmutableArray<Diagnostic> InGenerated, ImmutableArray<Diagnostic> InSource, Compilation Compilation);

	/// <summary>Runs both generators, compiles the source as a library with nullable enabled and sorts the diagnostics by where they were reported.</summary>
	private static CompileResult Compile(string source, params MetadataReference[] extraReferences) {
		SyntaxTree sourceTree = CSharpSyntaxTree.ParseText(source, _compileParseOptions);
		CSharpCompilation compilation = CSharpCompilation.Create(
			nameof(ForwardersGeneratorTests),
			[sourceTree],
			[.. _references, .. extraReferences],
			new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable, allowUnsafe: true)
		);

		GeneratorDriver driver = CSharpGeneratorDriver.Create(
			[new ForwardersGenerator().AsSourceGenerator(), new ExternalForwardersGenerator().AsSourceGenerator()],
			parseOptions: _compileParseOptions
		);
		driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation updated, out ImmutableArray<Diagnostic> generatorDiagnostics);

		ImmutableArray<Diagnostic> diagnostics = [.. updated.GetDiagnostics().Where(static d => d.Severity >= DiagnosticSeverity.Warning)];

		return new(
			string.Join("\n", driver.GetRunResult().GeneratedTrees.Select(static t => t.GetText().ToString())),
			[.. diagnostics.Where(d => d.Location.SourceTree is { } tree && tree != sourceTree)],
			[.. diagnostics.Where(d => d.Location.SourceTree == sourceTree), .. generatorDiagnostics],
			updated
		);
	}

	/// <summary>Compiles a source into a separate assembly and returns it as a reference, the way an interface from another library reaches the compiler.</summary>
	private static MetadataReference CreateLibrary(string source) {
		CSharpCompilation library = CSharpCompilation.Create(
			"ForeignLibrary",
			[CSharpSyntaxTree.ParseText(source, _compileParseOptions)],
			_references,
			new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
		);

		using MemoryStream stream = new();
		Microsoft.CodeAnalysis.Emit.EmitResult emit = library.Emit(stream);
		Assert.True(emit.Success, string.Join(Environment.NewLine, emit.Diagnostics));

		return MetadataReference.CreateFromImage(stream.ToArray());
	}

	private static void AssertNoDiagnostics(ImmutableArray<Diagnostic> diagnostics) =>
		Assert.True(diagnostics.IsEmpty, string.Join(Environment.NewLine, diagnostics));
}
