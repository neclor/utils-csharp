// Indexer forwarding is disabled: extension-block indexers require Roslyn support that only
// shipped in .NET 11 Preview 6 (dotnet/roslyn#81607; the CS9282 "not allowed in an extension
// block" failure is tracked in dotnet/roslyn#80312). Consumers on the current stable toolchain
// (.NET 10) cannot compile generated indexer members inside an `extension` block at all, so this
// is disabled project-wide for now rather than gated behind a language-version check.
//
// To re-enable once a stable SDK supports it:
//   1. ForwardersGenerator.MemberSelection.cs:
//      - GetMemberKey: replace `IPropertySymbol { IsIndexer: true } => null,` with
//        `IPropertySymbol { IsIndexer: true } indexer => $"X:{indexer.Parameters.GetParametersKey()}",`
//      - IsForwardable: replace `IPropertySymbol { IsIndexer: true } => false,` with
//        `IPropertySymbol { IsIndexer: true } indexer => GetForwardableAccessors(indexer) is not (null, null),`
//      - SelectMembers: reinstate an `indexers` list, add back
//        `case IPropertySymbol { IsIndexer: true }: indexers.Add(member); break;`, sort it with
//        CompareIndexers below, and return `[.. properties, .. indexers, .. methods]`.
//   2. ForwardersGenerator.MemberSynthesis.cs: replace the
//      `IPropertySymbol { IsIndexer: true } => null,` branch in CreateMember with
//      `IPropertySymbol { IsIndexer: true } indexer => CreateIndexer(indexer, receiverName, accessibility.Value, cancellationToken),`
//
// namespace Neclor.Utils.Generators;
//
// internal sealed partial class ForwardersGenerator {
// 	private static int CompareIndexers(IPropertySymbol a, IPropertySymbol b) {
// 		string aType = a.Parameters.Length > 0 ? a.Parameters[0].Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) : "";
// 		string bType = b.Parameters.Length > 0 ? b.Parameters[0].Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) : "";
//
// 		int byType = string.CompareOrdinal(aType, bType);
// 		if (byType != 0) return byType;
//
// 		int byCount = a.Parameters.Length.CompareTo(b.Parameters.Length);
// 		return byCount != 0 ? byCount : string.CompareOrdinal(a.Parameters.GetParametersKey(), b.Parameters.GetParametersKey());
// 	}
//
// 	private static IndexerDeclarationSyntax? CreateIndexer(IPropertySymbol indexer, string receiverName, SyntaxKind accessibility, CancellationToken cancellationToken) {
// 		(SyntaxKind? getAccessibility, SyntaxKind? setAccessibility) = GetForwardableAccessors(indexer);
// 		if (getAccessibility is null && setAccessibility is null) return null;
//
// 		IndexerDeclarationSyntax original = (IndexerDeclarationSyntax)indexer.DeclaringSyntaxReferences[0].GetSyntax(cancellationToken);
// 		ExpressionSyntax indexerTarget = SyntaxFactory.ElementAccessExpression(
// 			SyntaxFactory.IdentifierName(receiverName),
// 			SyntaxFactory.BracketedArgumentList(SyntaxFactory.SeparatedList(original.ParameterList.Parameters.Select(static p => p.ToCallArgument())))
// 		);
//
// 		return original
// 			.WithoutTrivia()
// 			.WithAttributeLists(default)
// 			.WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(accessibility)))
// 			.WithExplicitInterfaceSpecifier(null)
// 			.WithExpressionBody(null)
// 			.WithSemicolonToken(default)
// 			.WithAccessorList(CreateAccessors(indexerTarget, getAccessibility, setAccessibility, accessibility));
// 	}
// }
