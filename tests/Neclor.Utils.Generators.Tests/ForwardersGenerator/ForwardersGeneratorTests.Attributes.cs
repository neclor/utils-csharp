using Microsoft.CodeAnalysis;
using Xunit;

namespace Neclor.Utils.Generators.Tests.Forwarders;

public partial class ForwardersGeneratorTests {
	private const string AttributesSource = """
		using System.Diagnostics.CodeAnalysis;
		using System.Runtime.CompilerServices;
		using Neclor.Utils.Annotations;

		[GenerateForwarders]
		public interface IFoo {
			bool TryGet<T>([NotNullWhen(true)] out T? value) where T : class;

			string Caller([CallerMemberName] string caller = "") => caller;

			[return: MaybeNull]
			string Maybe(string text);

			[AllowNull]
			string Name { get; set; }

			string Accessors {
				[return: MaybeNull] get;
				[param: AllowNull] set;
			}

			[ObsoleteDoesNotMatter]
			int Other(int value) => value;
		}

		public sealed class ObsoleteDoesNotMatterAttribute : System.Attribute;
		""";

	[Fact]
	public void CopiesNullabilityAndCallerInfoAttributes() {
		GeneratorDriverRunResult result = CreateDriver().RunGenerators(CreateCompilation(AttributesSource)).GetRunResult();
		string text = result.GeneratedTrees.Single().GetText().ToString();

		Assert.Contains("[global::System.Diagnostics.CodeAnalysis.NotNullWhenAttribute(true)] out T? value", text, StringComparison.Ordinal);
		Assert.Contains("[global::System.Runtime.CompilerServices.CallerMemberNameAttribute] string caller = \"\"", text, StringComparison.Ordinal);
		Assert.Contains("[return: global::System.Diagnostics.CodeAnalysis.MaybeNullAttribute]", text, StringComparison.Ordinal);
		Assert.Contains("[global::System.Diagnostics.CodeAnalysis.AllowNullAttribute]", text, StringComparison.Ordinal);
		Assert.Matches(@"\[return: global::System\.Diagnostics\.CodeAnalysis\.MaybeNullAttribute\]\s+get => instance_\.Accessors", text);
		Assert.Matches(@"\[param: global::System\.Diagnostics\.CodeAnalysis\.AllowNullAttribute\]\s+set => instance_\.Accessors = value", text);
		Assert.DoesNotContain("ObsoleteDoesNotMatter", text, StringComparison.Ordinal);
		Assert.Empty(result.Diagnostics);
	}

	[Fact]
	public void ForwardersKeepNullabilityAnalysisOfTheInterface() {
		CompileResult result = Compile("""
			#nullable enable
			using System.Diagnostics.CodeAnalysis;
			using System.Runtime.CompilerServices;
			using Neclor.Utils.Annotations;

			[GenerateForwarders]
			public interface IFoo {
				bool TryGet<T>([NotNullWhen(true)] out T? value) where T : class { value = null; return false; }

				string Caller([CallerMemberName] string caller = "") => caller;

				[return: NotNullIfNotNull("text")]
				string? Echo(string? text) => text;

				[AllowNull]
				string Name { get => ""; set { } }
			}

			public class Impl : IFoo { }

			public static class Use {
				public static int Good(Impl impl) {
					if (impl.TryGet<string>(out var value)) return value.Length;

					string echoed = impl.Echo("x");
					string caller = impl.Caller();
					impl.Name = null;
					return echoed.Length + caller.Length;
				}

				public static int Bad(Impl impl) {
					impl.TryGet<string>(out var value);
					return value.Length;
				}
			}
			""");

		AssertNoDiagnostics(result.InGenerated);

		// Only the call that ignores the result of TryGet is reported; everything else is understood exactly as through the interface.
		Diagnostic warning = Assert.Single(result.InSource);
		Assert.Equal("CS8602", warning.Id);
	}

	[Fact]
	public void ForwardersKeepObsoleteMarks() {
		CompileResult result = Compile("""
			using System;
			using Neclor.Utils.Annotations;

			[GenerateForwarders]
			public interface IFoo {
				[Obsolete("use New", true)]
				int Old() => 0;

				[Obsolete("careful")]
				int Warn() => 0;

				int New() => 1;

				int Value { get => 0; [Obsolete("use New", true)] set { } }
			}

			public class Impl : IFoo { }

			public static class Use {
				public static int CallNew(Impl impl) => impl.New();
				public static int CallOld(Impl impl) => impl.Old();
				public static int CallWarn(Impl impl) => impl.Warn();
				public static int ReadValue(Impl impl) => impl.Value;
				public static void WriteValue(Impl impl) => impl.Value = 1;
			}
			""");

		// The forwarders call obsolete members themselves, which is only allowed because they are obsolete too.
		AssertNoDiagnostics(result.InGenerated);
		Assert.Equal(["CS0618", "CS0619", "CS0619"], result.InSource.Select(static d => d.Id).Order());
	}
}
