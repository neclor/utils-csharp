using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neclor.Utils.Generators;

internal static class SyntaxFactoryExtensions {
	extension(ParameterSyntax parameter) {
		public ArgumentSyntax ToCallArgument() {
			ArgumentSyntax argument = SyntaxFactory.Argument(SyntaxFactory.IdentifierName(parameter.Identifier.Text));

			return parameter.Modifiers.Any(SyntaxKind.RefKeyword)
				? argument.WithRefOrOutKeyword(SyntaxFactory.Token(SyntaxKind.RefKeyword))
				: parameter.Modifiers.Any(SyntaxKind.OutKeyword)
					? argument.WithRefOrOutKeyword(SyntaxFactory.Token(SyntaxKind.OutKeyword))
					: parameter.Modifiers.Any(SyntaxKind.InKeyword)
						? argument.WithRefOrOutKeyword(SyntaxFactory.Token(SyntaxKind.InKeyword))
						: argument;
		}
	}

	extension(TypeParameterListSyntax? typeParameterList) {
		public SimpleNameSyntax WithTypeArgumentsFor(string name)
			=> typeParameterList is null
				? SyntaxFactory.IdentifierName(name)
				: SyntaxFactory.GenericName(SyntaxFactory.Identifier(name))
					.WithTypeArgumentList(SyntaxFactory.TypeArgumentList(SyntaxFactory.SeparatedList<TypeSyntax>(typeParameterList.Parameters.Select(static tp => SyntaxFactory.IdentifierName(tp.Identifier.Text)))));
	}

	extension(INamedTypeSymbol type) {
		public TypeParameterListSyntax? GetTypeParameterList()
			=> type.TypeParameters.Length == 0
				? null
				: SyntaxFactory.TypeParameterList(
					SyntaxFactory.SeparatedList(
						type.TypeParameters.Select(static tp
							=> SyntaxFactory.TypeParameter(
								default,
								tp.Variance switch {
									VarianceKind.In => SyntaxFactory.Token(SyntaxKind.InKeyword),
									VarianceKind.Out => SyntaxFactory.Token(SyntaxKind.OutKeyword),
									VarianceKind.None => default,
									_ => default
								},
								SyntaxFactory.Identifier(tp.Name)
							)
						)
					)
				);

		public TypeSyntax GetGenericTypeSyntax() {
			SimpleNameSyntax name = type.Arity == 0
				? SyntaxFactory.IdentifierName(type.Name)
				: SyntaxFactory.GenericName(SyntaxFactory.Identifier(type.Name))
					.WithTypeArgumentList(SyntaxFactory.TypeArgumentList(SyntaxFactory.SeparatedList<TypeSyntax>(type.TypeParameters.Select(static tp => SyntaxFactory.IdentifierName(tp.Name)))));

			return type.ContainingType is { } outer
				? SyntaxFactory.QualifiedName((NameSyntax)outer.GetGenericTypeSyntax(), name)
				: name;
		}

		public SyntaxList<TypeParameterConstraintClauseSyntax> GetConstraintClauses() {
			foreach (SyntaxReference reference in type.DeclaringSyntaxReferences) {
				if (reference.GetSyntax() is TypeDeclarationSyntax { ConstraintClauses.Count: > 0 } declaration) return declaration.ConstraintClauses;
			}

			return default;
		}

		public SyntaxList<UsingDirectiveSyntax> GetSourceUsings() {
			HashSet<string> seen = new(StringComparer.Ordinal);

			return [
				.. type.DeclaringSyntaxReferences
					.SelectMany(static reference => CollectUsings(reference.GetSyntax()))
					.Select(static u => u.WithoutTrivia())
					.Where(u => seen.Add(u.GetUsingIdentity()))
			];

			static IEnumerable<UsingDirectiveSyntax> CollectUsings(SyntaxNode declaration) {
				for (SyntaxNode? n = declaration; n is not null; n = n.Parent) {
					switch (n) {
						case BaseNamespaceDeclarationSyntax ns:
							foreach (UsingDirectiveSyntax u in ns.Usings) yield return u;

							break;

						case CompilationUnitSyntax root:
							foreach (UsingDirectiveSyntax u in root.Usings) yield return u;

							break;

						default:
							break;
					}
				}
			}
		}
	}

	extension(UsingDirectiveSyntax using_) {
		public string GetUsingIdentity()
			=> $"{(using_.StaticKeyword.IsKind(SyntaxKind.StaticKeyword) ? "static" : "namespace")}:{using_.Alias?.Name}:{using_.Name?.ToString() ?? using_.ToString()}";
	}

	extension(string attributeName) {
		public AttributeListSyntax AsAttributeList(string? argumentExpression = null)
			=> SyntaxFactory.AttributeList(
				SyntaxFactory.SingletonSeparatedList(
					SyntaxFactory.Attribute(
						SyntaxFactory.IdentifierName(attributeName),
						argumentExpression is null
							? null
							: SyntaxFactory.AttributeArgumentList(SyntaxFactory.SingletonSeparatedList(SyntaxFactory.AttributeArgument(SyntaxFactory.ParseExpression(argumentExpression))))
					)
				)
			);
	}

	extension(string text) {
		public string ToValidFileNameSegment(string additionalAllowedCharacters = "") {
			char[] chars = text.ToCharArray();
			for (int i = 0; i < chars.Length; i++) {
				if (!char.IsLetterOrDigit(chars[i]) && !additionalAllowedCharacters.Contains(chars[i])) chars[i] = '_';
			}

			return new(chars);
		}
	}

	extension(SyntaxList<UsingDirectiveSyntax> usings) {
		public SyntaxList<UsingDirectiveSyntax> EnsureUsing(string namespaceName) {
			UsingDirectiveSyntax directive = SyntaxFactory.UsingDirective(SyntaxFactory.ParseName(namespaceName));
			if (usings.Any(u => u.GetUsingIdentity() == directive.GetUsingIdentity())) return usings;

			int insertIndex = 0;
			while (insertIndex < usings.Count && usings[insertIndex].GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword)) insertIndex++;

			return usings.Insert(insertIndex, directive);
		}
	}

	extension(ISet<string> reserved) {
		public string MakeUniqueIdentifier(string preferred) {
			string candidate = preferred;
			while (reserved.Contains(candidate)) candidate += "_";

			return candidate;
		}
	}
}
