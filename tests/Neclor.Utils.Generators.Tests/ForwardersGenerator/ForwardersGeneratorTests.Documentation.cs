using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Neclor.Utils.Generators.Tests.Forwarders;

public partial class ForwardersGeneratorTests {
	[Fact]
	public void ForwardersInheritTheDocumentationOfTheInterfaceMembers() {
		CompileResult result = Compile("""
			using System.Collections.Generic;
			using Neclor.Utils.Annotations;

			namespace Docs;

			[GenerateForwarders]
			public interface IDocumented<T, TKey> where T : class {
				/// <summary>Plain method.</summary>
				int Plain(int value, ref string text, out long number, in double d) { number = 0; return 0; }

				/// <summary>Generic method.</summary>
				TResult Generic<TResult, TOther>(T item, List<TOther> list, TKey[] keys) where TResult : new() => new();

				/// <summary>Property.</summary>
				T Property => default!;

				/// <summary>Indexer.</summary>
				T this[TKey key, int index] => default!;
			}
			""");

		AssertNoDiagnostics(result.InGenerated);
		AssertNoDiagnostics(result.InSource);

		string[] ids = [.. Regex.Matches(result.Generated, "<inheritdoc cref=\"([^\"]+)\"/>").Select(static m => m.Groups[1].Value)];
		Assert.Equal(4, ids.Length);

		// An id that names nothing gives the forwarder no documentation, silently, so each one has to lead back to the interface member.
		foreach (string id in ids) {
			ISymbol? symbol = DocumentationCommentId.GetFirstSymbolForDeclarationId(id, result.Compilation);
			Assert.True(symbol is { ContainingType.Name: "IDocumented" }, $"'{id}' does not lead to a member of the interface.");
		}
	}
}
