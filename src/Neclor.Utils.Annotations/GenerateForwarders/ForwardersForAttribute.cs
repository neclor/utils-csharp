namespace Neclor.Utils.Annotations;

/// <summary>
/// Generates forwarders for the members of <paramref name="interfaceType"/>, which can be an interface you do not own,
/// as if it was marked with <see cref="GenerateForwardersAttribute"/>, but the generated forwarders are <see langword="internal"/>. The attribute can be repeated for several interfaces.
/// </summary>
/// <param name="interfaceType">The interface; write a generic one as an open type, for example <c>typeof(IDictionary&lt;,&gt;)</c>.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class ForwardersForAttribute(Type interfaceType) : Attribute {
	/// <summary>The interface the forwarders are generated for.</summary>
	public Type InterfaceType { get; } = interfaceType;
}
