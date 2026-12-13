namespace Neclor.Utils.Annotations;

/// <summary>
/// Generates extension members that make the members of an interface callable directly on the types implementing it.
/// Only the members declared in the interface itself are forwarded; use <see cref="NoForwardAttribute"/> to skip one.
/// </summary>
/// <remarks>
/// On an interface, it applies to that interface. On an assembly, it applies to the interface given in the constructor,
/// which can be an interface you do not own. Requires C# 15 or later.
/// </remarks>
[AttributeUsage(AttributeTargets.Interface | AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class GenerateForwardersAttribute : Attribute {
	/// <summary>The interface named on an assembly, or <see langword="null"/> when placed on the interface itself.</summary>
	public Type? InterfaceType { get; }

	/// <summary>Use on an interface to forward its own members.</summary>
	public GenerateForwardersAttribute() { }

	/// <summary>Use on an assembly to forward the members of <paramref name="interfaceType"/>.</summary>
	/// <param name="interfaceType">The interface; write a generic one as an open type, for example <c>typeof(IDictionary&lt;,&gt;)</c>.</param>
	public GenerateForwardersAttribute(Type interfaceType) => InterfaceType = interfaceType;
}
