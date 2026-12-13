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
	public void ForwardersKeepAttributesThatChangeHowTheCallIsAnalyzed() {
		CompileResult result = Compile("""
			#nullable enable
			using System;
			using System.Diagnostics.CodeAnalysis;
			using Neclor.Utils.Annotations;

			[GenerateForwarders]
			public interface IFoo {
				[DoesNotReturn]
				void Fail() => throw new InvalidOperationException();

				void Throw([DoesNotReturnIf(true)] bool condition) { }

				[Experimental("EXP0001")]
				int Unstable() => 0;

				int Reflect([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicFields)] Type type) => 0;

				[RequiresUnreferencedCode("trimming", Url = "https://example.com")]
				int Trimmed() => 0;
			}

			public class Impl : IFoo { }

			public static class Use {
				public static int AfterFail(Impl impl, string? text) {
					if (text is null) impl.Fail();
					return text.Length;
				}

				public static int AfterThrow(Impl impl, string? text) {
					impl.Throw(text is null);
					return text.Length;
				}

				public static int Call(Impl impl) => impl.Unstable() + impl.Reflect(typeof(string)) + impl.Trimmed();
			}
			""");

		// Honoured by the forwarders, the code after Fail() and Throw() is known to have a non-null text. Only the experimental call is reported.
		AssertNoDiagnostics(result.InGenerated);
		Assert.Contains("DynamicallyAccessedMembersAttribute((global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes)(", result.Generated, StringComparison.Ordinal);
		Assert.Equal(["EXP0001"], result.InSource.Select(static d => d.Id));
	}

	[Fact]
	public void ForwardersKeepAttributeArgumentsThatAreNullOrArrays() {
		CompileResult result = Compile("""
			using System;
			using System.Diagnostics.CodeAnalysis;
			using Neclor.Utils.Annotations;

			[GenerateForwarders]
			public interface IFoo {
				[Obsolete(null)]
				int Old() => 0;

				int Pattern([StringSyntax("Regex", "a", 1)] string text) => 0;

				int Empty([StringSyntax("Regex")] string text) => 0;
			}
			""");

		AssertNoDiagnostics(result.InGenerated);
		Assert.Contains("ObsoleteAttribute(null)", result.Generated, StringComparison.Ordinal);
		Assert.Contains("StringSyntaxAttribute(\"Regex\", new object?[] { \"a\", 1 })", result.Generated, StringComparison.Ordinal);
		Assert.Contains("[global::System.Diagnostics.CodeAnalysis.StringSyntaxAttribute(\"Regex\")] string text", result.Generated, StringComparison.Ordinal);
	}

	[Fact]
	public void ForwardersKeepInterpolatedStringHandlerArguments() {
		CompileResult result = Compile("""
			using System.Runtime.CompilerServices;
			using Neclor.Utils.Annotations;

			[GenerateForwarders]
			public interface ILog {
				void WriteAt(int level, [InterpolatedStringHandlerArgument("level")] LogHandler handler) { }

				// The handler wants the interface itself, which an extension cannot give it: this one is left out and reported.
				void Write([InterpolatedStringHandlerArgument("")] LogHandler handler) { }
			}

			[InterpolatedStringHandler]
			public ref struct LogHandler {
				public LogHandler(int literalLength, int formattedCount, int level) { }

				public LogHandler(int literalLength, int formattedCount, ILog log) { }

				public void AppendLiteral(string text) { }

				public void AppendFormatted<T>(T value) { }
			}

			public class Impl : ILog { }

			public static class Use {
				public static void Call(Impl impl, int value) => impl.WriteAt(1, $"value {value}");
			}
			""");

		AssertNoDiagnostics(result.InGenerated);
		Assert.Contains("InterpolatedStringHandlerArgumentAttribute(\"level\")", result.Generated, StringComparison.Ordinal);
		Assert.DoesNotContain(" Write(", result.Generated, StringComparison.Ordinal);
		Assert.Equal(["NRFWDGEN005"], result.InSource.Select(static d => d.Id));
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
