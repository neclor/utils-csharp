namespace Neclor.Utils.Annotations;

/// <summary>
/// Generates extension members that make the members of this interface callable directly on the types implementing it.
/// Only the members declared in the interface itself are forwarded; use <see cref="NoForwardAttribute"/> to skip one.
/// </summary>
/// <remarks>
/// To do the same for an interface you do not own, use <see cref="ForwardersForAttribute"/>. Requires C# 15 or later.
/// </remarks>
[AttributeUsage(AttributeTargets.Interface)]
public sealed class GenerateForwardersAttribute : Attribute;
