using Neclor.Utils.Annotations;

namespace Neclor.Utils.Generators.Sample;

[GenerateForwarders]
public interface IGreeter {
	string Name { get; }

	string Greet() => $"Hello, {Name}!";
}

public sealed class Greeter(string name) : IGreeter {
	public string Name { get; } = name;
}

public class ForwardersExamples {
	public string Greet(Greeter greeter) => greeter.Greet();
}
