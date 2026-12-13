using Microsoft.CodeAnalysis;
using Xunit;

namespace Neclor.Utils.Generators.Tests.Forwarders;

public partial class ForwardersGeneratorTests {
	private const string ForeignInterfaceWithInternalSetter = """
		public interface IForeign {
			int Value { get => 0; internal set { } }
		}
		""";

	private const string UseOfForeignInterface = """
		using Neclor.Utils.Annotations;

		[assembly: ForwardersFor(typeof(IForeign))]

		public class Impl : IForeign { }

		public static class Use {
			public static int Read(Impl impl) => impl.Value;
		}
		""";

	[Fact]
	public void LeavesOutAnAccessorOfAnotherAssemblyThatIsNotVisible() {
		CompileResult result = Compile(UseOfForeignInterface, CreateLibrary(ForeignInterfaceWithInternalSetter));

		// The setter is internal to the other assembly: calling it would not compile, so only the getter is forwarded.
		AssertNoDiagnostics(result.InGenerated);
		AssertNoDiagnostics(result.InSource);
		Assert.Contains("get => instance_.Value;", result.Generated, StringComparison.Ordinal);
		Assert.DoesNotContain("set =>", result.Generated, StringComparison.Ordinal);
	}

	[Fact]
	public void ForwardsAnAccessorOfAnotherAssemblyThatLetsThisOneSeeItsInternals() {
		CompileResult result = Compile(
			UseOfForeignInterface,
			CreateLibrary("[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"" + nameof(ForwardersGeneratorTests) + "\")]\n" + ForeignInterfaceWithInternalSetter)
		);

		AssertNoDiagnostics(result.InGenerated);
		Assert.Contains("get => instance_.Value;", result.Generated, StringComparison.Ordinal);
		Assert.Contains("set => instance_.Value = value;", result.Generated, StringComparison.Ordinal);
	}

	[Fact]
	public void KeepsAParameterThatCanBeLeftOutButHasNoDefaultValue() {
		CompileResult result = Compile("""
			using System.Runtime.InteropServices;
			using Neclor.Utils.Annotations;

			[GenerateForwarders]
			public interface IOptional {
				int Run([Optional] int x, int y = 5);
			}

			public class Impl : IOptional {
				public int Run(int x, int y) => x + y;
			}

			public static class Use {
				public static int Call(Impl impl) => impl.Run();
			}
			""");

		// Run() with no arguments reaches the forwarder, because it kept [Optional]; y keeps its value as a default, not as a second attribute.
		AssertNoDiagnostics(result.InGenerated);
		AssertNoDiagnostics(result.InSource);
		Assert.Contains("[global::System.Runtime.InteropServices.Optional] int x, int y = 5", result.Generated, StringComparison.Ordinal);
	}

	[Fact]
	public void KeepsAParameterThatCanBeLeftOutInAnotherAssembly() {
		CompileResult result = Compile(
			"""
			using Neclor.Utils.Annotations;

			[assembly: ForwardersFor(typeof(IOptional))]

			public class Impl : IOptional {
				public int Run(int x) => x;
			}

			public static class Use {
				public static int Call(Impl impl) => impl.Run();
			}
			""",
			CreateLibrary("""
				public interface IOptional {
					int Run([System.Runtime.InteropServices.Optional] int x);
				}
				""")
		);

		AssertNoDiagnostics(result.InGenerated);
		AssertNoDiagnostics(result.InSource);
		Assert.Contains("[global::System.Runtime.InteropServices.Optional] int x", result.Generated, StringComparison.Ordinal);
	}
}
