using Microsoft.CodeAnalysis;
using Neclor.Utils.Annotations;

namespace Neclor.Utils.Generators.Forwarders;

internal static class MemberSelector {
	private enum MemberFate {
		Skip,
		Forward,
		Unforwardable
	}

	public static (IReadOnlyList<ISymbol> Forwardable, IReadOnlyList<ISymbol> Unforwardable) Select(INamedTypeSymbol interfaceSymbol, IAssemblySymbol assembly, CancellationToken cancellationToken) {
		List<ISymbol> properties = [];
		List<ISymbol> indexers = [];
		List<ISymbol> methods = [];
		List<ISymbol> unforwardable = [];

		foreach (ISymbol member in interfaceSymbol.GetMembers()) {
			cancellationToken.ThrowIfCancellationRequested();

			switch (Classify(member, assembly)) {
				case MemberFate.Forward: {
					(
						member switch {
							IMethodSymbol => methods,
							IPropertySymbol { IsIndexer: true } => indexers,
							_ => properties
						}
					).Add(member);

					break;
				}

				case MemberFate.Unforwardable: unforwardable.Add(member); break;

				case MemberFate.Skip:
				default:
					break;
			}
		}

		return ([.. Sort(properties), .. Sort(indexers), .. Sort(methods)], unforwardable);

		static IEnumerable<ISymbol> Sort(IEnumerable<ISymbol> members) =>
			members.OrderBy(static member => member.GetSignatureKey(), StringComparer.Ordinal);
	}

	private static MemberFate Classify(ISymbol member, IAssemblySymbol assembly) =>
		member.IsStatic
		|| member.IsExplicitInterfaceImplementation()
		|| member.HasAttribute<NoForwardAttribute>()
		|| ForwarderAccessibility.ForForwarder(member.DeclaredAccessibility) is null
		|| !IsAccessibleFrom(member, assembly)
			? MemberFate.Skip
			: member switch {
				IMethodSymbol { MethodKind: MethodKind.Ordinary } =>
					HandlerNeedsReceiver(member)
						? MemberFate.Unforwardable
						: MemberFate.Forward,
				IPropertySymbol property when ForwarderAccessibility.ForAccessors(property) is not (null, null) =>
					HandlerNeedsReceiver(member)
						? MemberFate.Unforwardable
						: MemberFate.Forward,
				IEventSymbol => MemberFate.Unforwardable,
				_ => MemberFate.Skip
			};

	private static bool IsAccessibleFrom(ISymbol member, IAssemblySymbol assembly) =>
		member.DeclaredAccessibility == Accessibility.Public
		|| SymbolEqualityComparer.Default.Equals(member.ContainingAssembly, assembly)
		|| member.ContainingAssembly.GivesAccessTo(assembly);

	// [InterpolatedStringHandlerArgument("")] hands the receiver to the handler; an extension cannot do that (CS8944).
	private static bool HandlerNeedsReceiver(ISymbol member) =>
		member.GetParameters()
			.Any(static parameter =>
				parameter.GetAttributes()
					.Any(static attribute =>
						attribute.AttributeClass?.ToDisplayString() == "System.Runtime.CompilerServices.InterpolatedStringHandlerArgumentAttribute"
						&& attribute.ConstructorArguments.Any(static argument => argument.Kind == TypedConstantKind.Array
							? argument.Values.Any(static item => item.Value is "")
							: argument.Value is ""
						)
					)
			);
}
