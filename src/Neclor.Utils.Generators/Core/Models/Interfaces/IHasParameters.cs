using Neclor.Utils.Generators.Collections;

namespace Neclor.Utils.Generators.Models;

internal interface IHasParameters {
	EquatableArray<ParameterModel> Parameters { get; }
}
