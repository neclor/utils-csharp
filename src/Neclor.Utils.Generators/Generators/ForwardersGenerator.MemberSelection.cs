using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Neclor.Utils.Generators;

internal sealed partial class ForwardersGenerator {
	private static List<ISymbol> SelectMembers(INamedTypeSymbol interfaceSymbol) {
		HashSet<string> claimed = new(StringComparer.Ordinal);
		List<ISymbol> properties = [];
		List<ISymbol> methods = [];

		List<INamedTypeSymbol> interfaces = [interfaceSymbol, .. interfaceSymbol.AllInterfaces];

		foreach (INamedTypeSymbol type in interfaces) {
			foreach (ISymbol member in type.GetMembers()) {
				if (member.IsExplicitInterfaceImplementation()) continue;

				string? key = GetMemberKey(member);
				if (key is null || !claimed.Add(key)) continue;
				if (!IsForwardable(member)) continue;

				switch (member) {
					case IPropertySymbol:
						properties.Add(member);
						break;
					case IMethodSymbol:
						methods.Add(member);
						break;
					default:
						break;
				}
			}
		}

		properties.Sort(static (a, b) => string.CompareOrdinal(a.Name, b.Name));
		methods.Sort(static (a, b) => {
			int byName = string.CompareOrdinal(a.Name, b.Name);
			return byName != 0 ? byName : ((IMethodSymbol)a).Parameters.Length.CompareTo(((IMethodSymbol)b).Parameters.Length);
		});

		return [.. properties, .. methods];
	}

	private static string? GetMemberKey(ISymbol member)
		=> member switch {
			IMethodSymbol { MethodKind: MethodKind.Ordinary } method => $"M:{method.Name}:{method.TypeParameters.Length}:{method.Parameters.GetParametersKey()}",
			IPropertySymbol { IsIndexer: true } => null,
			IPropertySymbol property => $"P:{property.Name}",
			_ => null
		};

	private static bool IsForwardable(ISymbol member) {
		if (member.IsStatic || member.IsAbstract) return false;
		if (GetForwardableAccessibility(member.DeclaredAccessibility) is null) return false;

		return member switch {
			IMethodSymbol { MethodKind: MethodKind.Ordinary } => true,
			IPropertySymbol { IsIndexer: true } => false,
			IPropertySymbol property => GetForwardableAccessors(property) is not (null, null),
			_ => false
		};
	}

	private static (SyntaxKind? Get, SyntaxKind? Set) GetForwardableAccessors(IPropertySymbol property) {
		SyntaxKind? get = property.GetMethod is { IsAbstract: false } getter ? GetForwardableAccessibility(getter.DeclaredAccessibility) : null;
		SyntaxKind? set = property.SetMethod is { IsAbstract: false } setter ? GetForwardableAccessibility(setter.DeclaredAccessibility) : null;
		return (get, set);
	}

	private static SyntaxKind? GetForwardableAccessibility(Accessibility accessibility) {
		SyntaxTokenList modifiers = accessibility.ToAccessibilityModifiers();
		if (modifiers.Any(SyntaxKind.PublicKeyword)) return SyntaxKind.PublicKeyword;
		if (modifiers.Any(SyntaxKind.InternalKeyword)) return SyntaxKind.InternalKeyword;
		return null;
	}

	private static string GetReceiverName(List<ISymbol> members) {
		HashSet<string> usedNames = new(StringComparer.Ordinal);
		foreach (ISymbol member in members) {
			foreach (IParameterSymbol parameter in member.GetParameters()) usedNames.Add(parameter.Name);
		}

		return usedNames.MakeUniqueIdentifier("instance");
	}
}
