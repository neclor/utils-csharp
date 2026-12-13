using Xunit;

namespace Neclor.Utils.Generators.Tests.Forwarders;

public partial class ForwardersGeneratorTests {
	private const string SignaturesSource = """
		#nullable enable
		using System;
		using System.Collections.Generic;
		using System.Threading;
		using System.Threading.Tasks;
		using Neclor.Utils.Annotations;

		namespace Shapes;

		public struct Big { public int A; }

		[GenerateForwarders]
		public interface IShapes<TItem, TKey> where TItem : class where TKey : notnull {
			// Constraints of every kind on method type parameters.
			TResult Struct<TResult>() where TResult : struct => default;
			TResult Class<TResult>() where TResult : class => null!;
			TResult NullableClass<TResult>() where TResult : class? => null!;
			TResult NotNull<TResult>() where TResult : notnull => default!;
			TResult Unmanaged<TResult>() where TResult : unmanaged => default;
			TResult New<TResult>() where TResult : new() => new();
			TResult Based<TResult, TBase>() where TResult : TBase, new() where TBase : class => new();
			TResult RefStruct<TResult>(scoped in TResult value) where TResult : allows ref struct => throw new NotSupportedException();
			TNumber Sum<TNumber>(TNumber a, TNumber b) where TNumber : System.Numerics.INumber<TNumber> => a + b;

			// Parameter kinds.
			int Params(params int[] values) => values.Length;
			int ParamsSpan(params ReadOnlySpan<int> values) => values.Length;
			int ParamsList(params List<int> values) => values.Count;
			void Ref(ref int a, out int b, in int c, ref readonly int d) { b = 0; }
			int Scoped(scoped ref int a, scoped Span<int> span) => span.Length;
			int Defaults(int a = 1, string? b = null, string c = "text", Big d = default, int? e = null, TKey? f = default) => a;
			int Optional(CancellationToken token = default, char ch = '\n', double x = double.NaN, long big = long.MaxValue) => 0;

			// Return kinds.
			ref int RefReturn(ref int a) => ref a;
			ref readonly int RefReadonlyReturn(ref int a) => ref a;
			(int First, string? Second) Tuple((int, string) pair, (int A, int B) named = default) => (1, null);
			Dictionary<TKey, List<TItem?>> Nested(IEnumerable<KeyValuePair<TKey, TItem>> pairs) => [];
			TItem? Nullable() => null;
			dynamic Dynamic(dynamic value) => value;
			Task<TItem> Async(CancellationToken token) => Task.FromResult<TItem>(null!);
			IAsyncEnumerable<TItem> Stream() => throw new NotSupportedException();

			// Names that need escaping.
			int Event(int @class, int @params = 0, int @namespace = 0) => @class;
			int @object { get => 0; }

			// Properties of every shape.
			ref int RefProperty { get; }
			TItem? Both { get => null; set { } }
			TItem Init { get => null!; init { } }
			TItem SetOnly { set { } }
			int Mixed { get => 0; protected set { } }
		}

		public class Impl<TItem, TKey> : IShapes<TItem, TKey> where TItem : class where TKey : notnull {
			int _value;
			public ref int RefProperty => ref _value;
			public TItem Init { get; init; } = null!;
			public TItem SetOnly { set { } }
		}

		public static class Use {
			public static int Call(Impl<string, int> impl) {
				int a = 1, b, c = 2;
				impl.Ref(ref a, out b, in c, in c);
				return impl.Params(1, 2) + impl.ParamsSpan(1, 2) + impl.ParamsList(1, 2) + impl.Defaults() + impl.Defaults(2, "x")
					+ impl.Sum(1, 2) + impl.RefReturn(ref a)
					+ impl.RefReadonlyReturn(ref a) + impl.Event(1) + impl.@object + impl.RefProperty + impl.Scoped(ref a, new int[1]);
			}
		}
		""";

	[Fact]
	public void ForwardersCompileForEveryShapeOfSignature() {
		CompileResult result = Compile(SignaturesSource);

		AssertNoDiagnostics(result.InGenerated);
		AssertNoDiagnostics(result.InSource);
	}

	[Fact]
	public void ForwardersWithPointersInTheSignatureAreUnsafe() {
		CompileResult result = Compile("""
			using Neclor.Utils.Annotations;

			[GenerateForwarders]
			public unsafe interface IPointers {
				int Pointer(int* p) => 0;
				int* Return() => null;
				int Function(delegate*<int> f) => 0;
				int Array(int*[] pointers) => 0;
				int this[int* p] => 0;
				int* Property => null;
				int Plain(int a) => a;
			}

			public class Impl : IPointers { }

			public static unsafe class Use {
				public static int Call(Impl impl, int* p, delegate*<int> f) => impl.Pointer(p) + *impl.Return() + impl.Function(f) + impl.Array([p]) + impl[p] + *impl.Property + impl.Plain(1);
			}
			""");

		AssertNoDiagnostics(result.InGenerated);
		AssertNoDiagnostics(result.InSource);

		// Only the forwarders that need it are unsafe.
		Assert.Contains("public unsafe int Pointer(", result.Generated, StringComparison.Ordinal);
		Assert.Contains("public int Plain(", result.Generated, StringComparison.Ordinal);
	}

	[Fact]
	public void ForwardersOfAnObsoleteInterfaceAreObsoleteToo() {
		CompileResult result = Compile("""
			using Neclor.Utils.Annotations;

			[System.Obsolete("use another", true)]
			[GenerateForwarders]
			public interface IMarked { int Value => 0; }
			""");

		// The generated class calls the interface itself, which is only allowed from inside something obsolete too.
		AssertNoDiagnostics(result.InGenerated);
	}
}
