using Xunit;

namespace Neclor.Utils.Generators.Tests.Forwarders;

public partial class ForwardersGeneratorTests {
	private const string GenericMethodInGenericInterface = """
		using Neclor.Utils.Annotations;

		[GenerateForwarders]
		public interface IFoo<T> {
			R Convert<R>(T value) => default!;
			R Infer<R>(R value) => value;
		}

		public class MyFoo : IFoo<int> { }
		""";

	[Fact]
	public void GenericMethodOfGenericInterfaceCannotBeCalledWithExplicitTypeArguments() {
		CompileResult result = Compile(GenericMethodInGenericInterface + """

			public static class Use {
				public static string Call(MyFoo foo) => foo.Convert<string>(5);
			}
			""");

		AssertNoDiagnostics(result.InGenerated);
		Assert.Contains(result.InSource, static d => d.Id == "CS1061");
	}

	[Fact]
	public void GenericMethodOfGenericInterfaceIsForwardedWhenTypeArgumentsAreInferred() {
		CompileResult result = Compile(GenericMethodInGenericInterface + """

			public static class Use {
				public static string Call(MyFoo foo) => foo.Infer("text");
			}
			""");

		AssertNoDiagnostics(result.InGenerated);
		AssertNoDiagnostics(result.InSource);
	}

	[Fact]
	public void GenericMethodOfGenericInterfaceCanBeCalledWithExplicitTypeArgumentsThroughTheInterface() {
		CompileResult result = Compile(GenericMethodInGenericInterface + """

			public static class Use {
				public static string Call(MyFoo foo) => ((IFoo<int>)foo).Convert<string>(5);
			}
			""");

		AssertNoDiagnostics(result.InGenerated);
		AssertNoDiagnostics(result.InSource);
	}
}
