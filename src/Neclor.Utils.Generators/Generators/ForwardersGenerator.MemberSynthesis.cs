using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neclor.Utils.Generators;

internal sealed partial class ForwardersGenerator {
	private static MemberDeclarationSyntax? CreateMember(ISymbol member, string receiverName, CancellationToken cancellationToken) {
		SyntaxKind? accessibility = GetForwardableAccessibility(member.DeclaredAccessibility);
		return accessibility is null
			? null
			: member switch {
				IMethodSymbol { MethodKind: MethodKind.Ordinary } method => CreateMethod(method, receiverName, accessibility.Value, cancellationToken),
				IPropertySymbol { IsIndexer: true } => null,
				IPropertySymbol property => CreateProperty(property, receiverName, accessibility.Value, cancellationToken),
				_ => null
			};
	}

	private static MethodDeclarationSyntax CreateMethod(IMethodSymbol method, string receiverName, SyntaxKind accessibility, CancellationToken cancellationToken) {
		MethodDeclarationSyntax original = (MethodDeclarationSyntax)method.DeclaringSyntaxReferences[0].GetSyntax(cancellationToken);
		ExpressionSyntax call = SyntaxFactory.InvocationExpression(
			SyntaxFactory.MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression, SyntaxFactory.IdentifierName(receiverName), original.TypeParameterList.WithTypeArgumentsFor(method.Name)),
			SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(original.ParameterList.Parameters.Select(static p => p.ToCallArgument())))
		);

		if (method.RefKind is RefKind.Ref or RefKind.RefReadOnly) {
			call = SyntaxFactory.RefExpression(call);
		}

		return original
			.WithoutTrivia()
			.WithAttributeLists(SyntaxFactory.SingletonList(AggressiveInliningAttributeList()))
			.WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(accessibility)))
			.WithExplicitInterfaceSpecifier(null)
			.WithBody(null)
			.WithExpressionBody(SyntaxFactory.ArrowExpressionClause(call))
			.WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken));
	}

	private static PropertyDeclarationSyntax? CreateProperty(IPropertySymbol property, string receiverName, SyntaxKind accessibility, CancellationToken cancellationToken) {
		(SyntaxKind? getAccessibility, SyntaxKind? setAccessibility) = GetForwardableAccessors(property);
		if (getAccessibility is null && setAccessibility is null) return null;

		PropertyDeclarationSyntax original = (PropertyDeclarationSyntax)property.DeclaringSyntaxReferences[0].GetSyntax(cancellationToken);
		ExpressionSyntax propertyTarget = SyntaxFactory.MemberAccessExpression(
			SyntaxKind.SimpleMemberAccessExpression,
			SyntaxFactory.IdentifierName(receiverName),
			SyntaxFactory.IdentifierName(property.Name)
		);

		return original
			.WithoutTrivia()
			.WithAttributeLists(default)
			.WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(accessibility)))
			.WithExplicitInterfaceSpecifier(null)
			.WithInitializer(null)
			.WithExpressionBody(null)
			.WithSemicolonToken(default)
			.WithAccessorList(CreateAccessors(propertyTarget, getAccessibility, setAccessibility, accessibility));
	}

	private static AccessorListSyntax CreateAccessors(ExpressionSyntax target, SyntaxKind? getAccessibility, SyntaxKind? setAccessibility, SyntaxKind memberAccessibility) {
		List<AccessorDeclarationSyntax> accessors = [];

		if (getAccessibility is { } get) {
			accessors.Add(CreateAccessor(SyntaxKind.GetAccessorDeclaration, get, memberAccessibility, target));
		}

		if (setAccessibility is not { } set) return SyntaxFactory.AccessorList(SyntaxFactory.List(accessors));

		ExpressionSyntax assignment = SyntaxFactory.AssignmentExpression(SyntaxKind.SimpleAssignmentExpression, target, SyntaxFactory.IdentifierName("value"));
		accessors.Add(CreateAccessor(SyntaxKind.SetAccessorDeclaration, set, memberAccessibility, assignment));

		return SyntaxFactory.AccessorList(SyntaxFactory.List(accessors));
	}

	private static AccessorDeclarationSyntax CreateAccessor(SyntaxKind kind, SyntaxKind accessorAccessibility, SyntaxKind memberAccessibility, ExpressionSyntax body) {
		AccessorDeclarationSyntax accessor = SyntaxFactory.AccessorDeclaration(kind)
			.WithExpressionBody(SyntaxFactory.ArrowExpressionClause(body))
			.WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken));

		if (kind == SyntaxKind.GetAccessorDeclaration) {
			accessor = accessor.WithAttributeLists(SyntaxFactory.SingletonList(AggressiveInliningAttributeList()));
		}

		return accessorAccessibility == memberAccessibility ? accessor : accessor.WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(accessorAccessibility)));
	}

	private static AttributeListSyntax AggressiveInliningAttributeList()
		=> "MethodImpl".AsAttributeList("MethodImplOptions.AggressiveInlining");
}
