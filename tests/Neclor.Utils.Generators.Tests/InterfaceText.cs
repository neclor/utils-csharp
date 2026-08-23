using System.Numerics;
using Neclor.Utils.Annotations;

namespace Neclor.Utils.Generators.Tests;

public partial class ForwardersGeneratorTests {
	private const string InterfaceText = """
		using System.Numerics;
		using Neclor.Utils.Annotations;

		namespace TestNamespace;

		public interface IAProperties<TA, out TO> where TA : INumber<TA> {
			TA ANotImplementedProperty { get; set; }

			TA AImplementedProperty {
				get => TA.Zero;
				set => ANotImplementedProperty = value;
			}

			TA AOverrideProperty => TA.Zero;

			TA ARewriteProperty => TA.Zero;
		}

		public interface IAIndexers<TA> where TA : INumber<TA> {
			TA this[TA notImplemented] { get; set; }

			TA this[TA a, TA b] {
				get => TA.Zero;
				set => this[a] = value;
			}

			TA this[TA a, TA b, TA c] => TA.Zero;

			TA this[TA a, TA b, TA c, TA d] { get; }
		}

		public interface IA<TA, out TO> : IAProperties<TA, TO>, IAIndexers<TA> where TA : INumber<TA> {
			TNew ANotImplemented<TNew>(TA a) where TNew : INumber<TNew>;

			TNew AImplemented<TNew>(TA a, int b = 1) where TNew : INumber<TNew> => TNew.Zero;

			internal TNew AOverride<TNew>(TA a) where TNew : INumber<TNew> => TNew.Zero;

			internal TNew ARewrite<TNew>(TA a) where TNew : INumber<TNew> => TNew.Zero;
		}

		internal partial interface IB<TB, TA, out TO> : IA<TA, TO> where TB : INumber<TB> where TA : INumber<TA> {
			TB BNotImplementedProperty { get; set; }

			TB BImplementedProperty => TB.Zero;

			TB this[TB notImplemented] { get; set; }

			TB this[TB a, TB b] {
				get => TB.Zero;
				set => this[a] = value;
			}

			TA IAProperties<TA, TO>.AOverrideProperty => TA.Zero;

			new TA ARewriteProperty {
				get => TA.Zero;
				set => this[TA.Zero] = value;
			}

			TA IAProperties<TA, TO>.ARewriteProperty => ARewriteProperty;

			TA IAIndexers<TA>.this[TA a, TA b, TA c] => TA.Zero;

			new TA this[TA a, TA b, TA c, TA d] {
				get => TA.Zero;
				set => this[a, b] = value;
			}

			TA IAIndexers<TA>.this[TA a, TA b, TA c, TA d] => this[a, b, c, d];
		}

		[GenerateForwarders]
		internal partial interface IB<TB, TA, out TO> {
			TNew BNotImplemented<TNew>(TB a) where TNew : INumber<TNew>;

			TNew BImplemented<TNew>(TB a, int b = 1) where TNew : INumber<TNew> => TNew.Zero;

			TNew IA<TA, TO>.AOverride<TNew>(TA a) => TNew.Zero;

			new TNew ARewrite<TNew>(TA a) where TNew : INumber<TNew> => TNew.Zero;

			TNew IA<TA, TO>.ARewrite<TNew>(TA a) => ARewrite<TNew>(a);
		}
		""";
}

#pragma warning disable CA1515
public interface IAProperties<TA, out TO> where TA : INumber<TA> {
	TA ANotImplementedProperty { get; set; }

	TA AImplementedProperty {
		get => TA.Zero;
		set => ANotImplementedProperty = value;
	}

	TA AOverrideProperty => TA.Zero;

	TA ARewriteProperty => TA.Zero;
}

public interface IAIndexers<TA> where TA : INumber<TA> {
	TA this[TA notImplemented] { get; set; }

	TA this[TA a, TA b] {
		get => TA.Zero;
		set => this[a] = value;
	}

	TA this[TA a, TA b, TA c] => TA.Zero;

	TA this[TA a, TA b, TA c, TA d] { get; }
}

public interface IA<TA, out TO> : IAProperties<TA, TO>, IAIndexers<TA> where TA : INumber<TA> {
	TNew ANotImplemented<TNew>(TA a) where TNew : INumber<TNew>;

	TNew AImplemented<TNew>(TA a, int b = 1) where TNew : INumber<TNew> => TNew.Zero;

	internal TNew AOverride<TNew>(TA a) where TNew : INumber<TNew> => TNew.Zero;

	internal TNew ARewrite<TNew>(TA a) where TNew : INumber<TNew> => TNew.Zero;
}
#pragma warning restore CA1515

internal partial interface IB<TB, TA, out TO> : IA<TA, TO> where TB : INumber<TB> where TA : INumber<TA> {
	TB BNotImplementedProperty { get; set; }

	TB BImplementedProperty => TB.Zero;

	TB this[TB notImplemented] { get; set; }

	TB this[TB a, TB b] {
		get => TB.Zero;
		set => this[a] = value;
	}

	TA IAProperties<TA, TO>.AOverrideProperty => TA.Zero;

	new TA ARewriteProperty {
		get => TA.Zero;
		set => this[TA.Zero] = value;
	}

	TA IAProperties<TA, TO>.ARewriteProperty => ARewriteProperty;

	TA IAIndexers<TA>.this[TA a, TA b, TA c] => TA.Zero;

	new TA this[TA a, TA b, TA c, TA d] {
		get => TA.Zero;
		set => this[a, b] = value;
	}

	TA IAIndexers<TA>.this[TA a, TA b, TA c, TA d] => this[a, b, c, d];
}

[GenerateForwarders]
internal partial interface IB<TB, TA, out TO> {
	TNew BNotImplemented<TNew>(TB a) where TNew : INumber<TNew>;

	TNew BImplemented<TNew>(TB a, int b = 1) where TNew : INumber<TNew> => TNew.Zero;

	TNew IA<TA, TO>.AOverride<TNew>(TA a) => TNew.Zero;

	new TNew ARewrite<TNew>(TA a) where TNew : INumber<TNew> => TNew.Zero;

	TNew IA<TA, TO>.ARewrite<TNew>(TA a) => ARewrite<TNew>(a);
}
