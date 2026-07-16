using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neclor.Utils.Generators;

[Generator]
public sealed class InterfaceExtensionsGenerator : IIncrementalGenerator {
	private const string AttrFullName = ".";

	public void Initialize(IncrementalGeneratorInitializationContext context) {
		IncrementalValuesProvider<InterfaceModel> models =
			context.SyntaxProvider.ForAttributeWithMetadataName(
				AttrFullName,
				static (node, _) => node is InterfaceDeclarationSyntax,
				static (ctx, ct) => Extract((INamedTypeSymbol)ctx.TargetSymbol, ct)
			);

		// C# 14 required by the *consumer* for `extension` blocks. Equatable bool -> cache-friendly.
		IncrementalValueProvider<bool> langOk = context.ParseOptionsProvider.Select(static (p, _)
			=> p is CSharpParseOptions { LanguageVersion: >= (LanguageVersion)1400 }
		);

		context.RegisterSourceOutput(
			models.Combine(langOk),
			static (spc, pair) => Execute(spc, pair.Left, pair.Right)
		);
	}

	// ================================================================
	// Display formats — Roslyn renders types, constraints and params.
	// ================================================================

	private static readonly SymbolDisplayFormat Fq =
		SymbolDisplayFormat.FullyQualifiedFormat
			.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

	private static readonly SymbolDisplayFormat FqNoConstraints =
		Fq.WithGenericsOptions(SymbolDisplayGenericsOptions.IncludeTypeParameters);

	private static readonly SymbolDisplayFormat FqWithConstraints =
		Fq.WithGenericsOptions(
			SymbolDisplayGenericsOptions.IncludeTypeParameters
			| SymbolDisplayGenericsOptions.IncludeTypeConstraints
		);

	// Full parameter declaration: "ref global::Ns.T? name = default" etc.
	private static readonly SymbolDisplayFormat ParamFormat = new(
		SymbolDisplayGlobalNamespaceStyle.Included,
		SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
		SymbolDisplayGenericsOptions.IncludeTypeParameters,
		parameterOptions: SymbolDisplayParameterOptions.IncludeParamsRefOut
		| SymbolDisplayParameterOptions.IncludeType
		| SymbolDisplayParameterOptions.IncludeName
		| SymbolDisplayParameterOptions.IncludeDefaultValue,
		miscellaneousOptions: SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier
		| SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers
	);

	/// <summary>Roslyn-built "where ..." clauses: render twice, take the suffix diff.</summary>
	private static string ConstraintsOf(ISymbol symbol) {
		string without = symbol.ToDisplayString(FqNoConstraints);
		string with = symbol.ToDisplayString(FqWithConstraints);
		return with.Length > without.Length ? with.Substring(without.Length).Trim() : "";
	}

	// ================================================================
	// Extraction: ISymbol world ends here. Only equatable models leave.
	// ================================================================

	private static InterfaceModel Extract(INamedTypeSymbol iface, CancellationToken ct) {
		ImmutableArray<A>.Builder instance = ImmutableArray.CreateBuilder<MemberModel>();
		ImmutableArray<A>.Builder statics = ImmutableArray.CreateBuilder<MemberModel>();
		ImmutableArray<SkippedMember>.Builder skipped = ImmutableArray.CreateBuilder<SkippedMember>();

		bool crtp = iface.Arity == 1
			&& iface.TypeParameters[0]
				.ConstraintTypes.Any(c =>
					SymbolEqualityComparer.Default.Equals(c.OriginalDefinition, iface)
				);

		bool staticBlockPossible = iface.Arity == 0 || crtp;

		// "IFoo<T>" -> its fully qualified name without type args, e.g. "global::Ns.IFoo"
		string fqOpenName = iface.ToDisplayString(Fq.WithGenericsOptions(SymbolDisplayGenericsOptions.None));

		foreach (ISymbol m in iface.GetMembers()) // own members only — inherited DIMs come from the base interface's generator run
		{
			ct.ThrowIfCancellationRequested();

			if (m.IsAbstract && !m.IsStatic) continue; // visible on class instances anyway
			if (m is IMethodSymbol em && !em.ExplicitInterfaceImplementations.IsEmpty) continue;
			if (m is IPropertySymbol ep && !ep.ExplicitInterfaceImplementations.IsEmpty) continue;

			string? acc = MapAccessibility(m.DeclaredAccessibility);
			if (acc is null) continue; // private/protected — silently skip

			switch (m) {
				case IMethodSymbol { MethodKind: MethodKind.Ordinary } method:
					if (method.IsStatic && method.IsAbstract) continue; // impl required on type; already callable

					if (method.IsStatic && !staticBlockPossible) {
						skipped.Add(Skip(m, "static member cannot be forwarded: type arguments would not be inferable (interface is generic but not CRTP)"));
						continue;
					}

					(method.IsStatic ? statics : instance).Add(ExtractMethod(method, acc));
					break;

				case IPropertySymbol prop:
					if (prop.IsStatic && prop.IsAbstract) continue;

					if (prop.IsStatic && !staticBlockPossible) {
						skipped.Add(Skip(m, "static member cannot be forwarded: type arguments would not be inferable"));
						continue;
					}

					MemberModel? pm = ExtractProperty(prop, acc);
					if (pm is null) {
						skipped.Add(Skip(m, "property has no forwardable accessor"));
						continue;
					}

					(prop.IsStatic ? statics : instance).Add(pm);
					break;

				case IEventSymbol when !m.IsAbstract: skipped.Add(Skip(m, "events cannot be forwarded via extension blocks")); break;

				case IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator or MethodKind.Conversion } when !m.IsAbstract: skipped.Add(Skip(m, "operators cannot be forwarded via extension blocks")); break;
			}
		}

		// Unique name for the static receiver's type parameter.
		string tself = "TSelf";
		while (iface.TypeParameters.Any(tp => tp.Name == tself)) tself += "_";

		return new(
			iface.ContainingNamespace.IsGlobalNamespace
				? null
				: iface.ContainingNamespace.ToDisplayString(),
			EffectiveTypeAccessibility(iface),
			iface.Name,
			iface.Arity,
			iface.Arity == 0
				? ""
				: "<" + string.Join(", ", iface.TypeParameters.Select(tp => tp.Name)) + ">",
			ConstraintsOf(iface),
			iface.ToDisplayString(FqNoConstraints),
			tself,
			!staticBlockPossible ? ""
			: iface.Arity == 0 ? $"where {tself} : {fqOpenName}"
			: $"where {tself} : {fqOpenName}<{tself}>",
			iface.Arity == 0 ? fqOpenName : $"{fqOpenName}<{tself}>",
			new(instance.ToImmutable()),
			new(statics.ToImmutable()),
			new(skipped.ToImmutable())
		);
	}

	private static MemberModel ExtractMethod(IMethodSymbol m, string acc) => new(
		MemberKind.Method,
		m.Name,
		acc,
		RefPrefix(m.RefKind) + m.ReturnType.ToDisplayString(Fq),
		m.RefKind is RefKind.Ref or RefKind.RefReadOnly,
		m.Arity == 0
			? ""
			: "<" + string.Join(", ", m.TypeParameters.Select(tp => tp.Name)) + ">",
		ConstraintsOf(m),
		new(m.Parameters.Select(ExtractParam).ToImmutableArray()),
		null,
		null,
		m.IsStatic && m.IsVirtual
	);

	private static MemberModel? ExtractProperty(IPropertySymbol p, string propAcc) {
		string? getAcc = p.GetMethod is { IsAbstract: false } g ? MapAccessibility(g.DeclaredAccessibility) : null;
		string? setAcc = p.SetMethod is { IsAbstract: false } s ? MapAccessibility(s.DeclaredAccessibility) : null;
		if (getAcc is null && setAcc is null) return null;

		return new(
			p.IsIndexer ? MemberKind.Indexer : MemberKind.Property,
			p.IsIndexer ? "this" : p.Name,
			propAcc,
			RefPrefix(p.RefKind) + p.Type.ToDisplayString(Fq),
			p.RefKind is RefKind.Ref or RefKind.RefReadOnly,
			"",
			"",
			new(p.Parameters.Select(ExtractParam).ToImmutableArray()),
			getAcc,
			setAcc,
			p.IsStatic && p.IsVirtual
		);
	}

	private static ParamModel ExtractParam(IParameterSymbol p) => new(
		p.ToDisplayString(ParamFormat), // Roslyn renders ref/out/in/params/type/name/default
		p.RefKind switch {
			RefKind.Ref => "ref " + p.Name,
			RefKind.Out => "out " + p.Name,
			RefKind.In => "in " + p.Name,
			_ => p.Name // params: keyword not repeated at call site
		}
	);

	private static string RefPrefix(RefKind k) => k switch {
		RefKind.Ref => "ref ",
		RefKind.RefReadOnly => "ref readonly ",
		_ => ""
	};

	private static string? MapAccessibility(Accessibility a) => a switch {
		Accessibility.Public => "public",
		Accessibility.Internal or Accessibility.ProtectedOrInternal => "internal",
		_ => null
	};

	/// <summary>internal if the interface or any containing type is not public.</summary>
	private static string EffectiveTypeAccessibility(INamedTypeSymbol type) {
		for (INamedTypeSymbol? t = type; t is not null; t = t.ContainingType) {
			if (t.DeclaredAccessibility != Accessibility.Public) {
				return "internal";
			}
		}

		return "public";
	}

	private static SkippedMember Skip(ISymbol m, string reason) {
		Location? loc = m.Locations.FirstOrDefault(l => l.IsInSource);
		FileLinePositionSpan lp = loc?.GetLineSpan() ?? default;
		return new(
			m.Name,
			reason,
			loc?.SourceTree?.FilePath ?? "",
			loc?.SourceSpan.Start ?? 0,
			loc?.SourceSpan.Length ?? 0,
			lp.StartLinePosition.Line,
			lp.StartLinePosition.Character,
			lp.EndLinePosition.Line,
			lp.EndLinePosition.Character
		);
	}

	// ================================================================
	// Output: strings only. No Roslyn objects reach this phase.
	// ================================================================

	private static readonly DiagnosticDescriptor LangVersionRule = new(
		"IEXT001",
		"C# 14 required",
		"Interface extension generation for '{0}' requires <LangVersion>14</LangVersion> or preview (extension blocks)",
		"Usage",
		DiagnosticSeverity.Error,
		true
	);

	private static readonly DiagnosticDescriptor SkippedRule = new(
		"IEXT002",
		"Member not forwarded",
		"Member '{0}' was not forwarded: {1}",
		"Usage",
		DiagnosticSeverity.Warning,
		true
	);

	private static readonly DiagnosticDescriptor InternalErrorRule = new(
		"IEXT999",
		"Generator error",
		"InterfaceExtensionsGenerator failed for '{0}': {1}",
		"Usage",
		DiagnosticSeverity.Error,
		true
	);

	private static void Execute(SourceProductionContext spc, InterfaceModel m, bool langOk) {
		try {
			foreach (SkippedMember s in m.Skipped) {
				spc.ReportDiagnostic(Diagnostic.Create(SkippedRule, RecreateLocation(s), s.Name, s.Reason));
			}

			if (m.InstanceMembers.Length == 0 && m.StaticMembers.Length == 0) {
				return;
			}

			if (!langOk) {
				spc.ReportDiagnostic(Diagnostic.Create(LangVersionRule, Location.None, m.ShortName));
				return;
			}

			spc.AddSource(Filename(m), Render(m));
		} catch (Exception e) {
			spc.ReportDiagnostic(Diagnostic.Create(InternalErrorRule, Location.None, m.ShortName, e.Message));
		}
	}

	private static Location RecreateLocation(SkippedMember s) =>
		s.FilePath.Length == 0
			? Location.None
			: Location.Create(
				s.FilePath,
				new(s.Start, s.Length),
				new(
					new(s.StartLine, s.StartChar),
					new(s.EndLine, s.EndChar)
				)
			);

	private static string Filename(InterfaceModel m) {
		string name = $"{m.Namespace}.{m.ShortName}`{m.Arity}.Extensions.g.cs";
		StringBuilder sb = new(name.Length);
		foreach (char c in name) {
			sb.Append(char.IsLetterOrDigit(c) || c is '.' or '`' or '_' ? c : '_');
		}

		return sb.ToString();
	}

	private static string Render(InterfaceModel m) {
		StringBuilder sb = new();
		sb.AppendLine("// <auto-generated/>");
		sb.AppendLine("#nullable enable");
		sb.AppendLine("#pragma warning disable");
		if (m.Namespace is not null) {
			sb.AppendLine($"namespace {m.Namespace};");
		}

		sb.AppendLine();
		sb.AppendLine($"{m.Accessibility} static class {m.ShortName}_{m.Arity}_Extensions");
		sb.AppendLine("{");

		if (m.InstanceMembers.Length > 0) {
			sb.Append($"    extension{m.TypeParams}({m.ReceiverType} self)");
			if (m.Constraints.Length > 0) sb.Append(' ').Append(m.Constraints);
			sb.AppendLine();
			sb.AppendLine("    {");
			foreach (MemberModel mem in m.InstanceMembers) {
				RenderMember(sb, mem, "self");
			}

			sb.AppendLine("    }");
		}

		if (m.StaticMembers.Length > 0) {
			sb.AppendLine();
			sb.AppendLine($"    extension<{m.TSelf}>({m.TSelf}) {m.StaticReceiverConstraint}");
			sb.AppendLine("    {");
			foreach (MemberModel mem in m.StaticMembers) {
				RenderMember(sb, mem, mem.IsStaticVirtual ? m.TSelf : m.StaticForwardTarget, true);
			}

			sb.AppendLine("    }");
		}

		sb.AppendLine("}");
		return sb.ToString();
	}

	private static void RenderMember(StringBuilder sb, MemberModel m, string target, bool isStatic = false) {
		string mod = isStatic ? "static " : "";
		string @ref = m.ReturnsByRef ? "ref " : "";
		string args = string.Join(", ", m.Params.Select(p => p.CallSite));
		string decls = string.Join(", ", m.Params.Select(p => p.Declaration));

		switch (m.Kind) {
			case MemberKind.Method:
				sb.Append($"        {m.Accessibility} {mod}{m.ReturnType} {m.Name}{m.TypeParams}({decls})");
				if (m.Constraints.Length > 0) sb.Append(' ').Append(m.Constraints);
				sb.AppendLine($" => {@ref}{target}.{m.Name}{m.TypeParams}({args});");
				break;

			case MemberKind.Property when m is { GetAcc: not null, SetAcc: null }: sb.AppendLine($"        {m.Accessibility} {mod}{m.ReturnType} {m.Name} => {@ref}{target}.{m.Name};"); break;

			case MemberKind.Property:
				sb.Append($"        {m.Accessibility} {mod}{m.ReturnType} {m.Name} {{ ");
				if (m.GetAcc is not null) {
					sb.Append($"{AccessorMod(m.Accessibility, m.GetAcc)}get => {@ref}{target}.{m.Name}; ");
				}

				if (m.SetAcc is not null) {
					sb.Append($"{AccessorMod(m.Accessibility, m.SetAcc)}set => {target}.{m.Name} = value; ");
				}

				sb.AppendLine("}");
				break;

			case MemberKind.Indexer:
				sb.Append($"        {m.Accessibility} {m.ReturnType} this[{decls}] {{ ");
				if (m.GetAcc is not null) {
					sb.Append($"{AccessorMod(m.Accessibility, m.GetAcc)}get => {@ref}{target}[{args}]; ");
				}

				if (m.SetAcc is not null) {
					sb.Append($"{AccessorMod(m.Accessibility, m.SetAcc)}set => {target}[{args}] = value; ");
				}

				sb.AppendLine("}");
				break;
		}
	}

	private static string AccessorMod(string memberAcc, string accessorAcc)
		=> accessorAcc == memberAcc ? "" : accessorAcc + " ";
}

// ====================================================================
// Models — pure equatable data. This is the pipeline's cache currency.
// ====================================================================

internal enum MemberKind { Method, Property, Indexer }

internal sealed record InterfaceModel(
	string? Namespace,
	string Accessibility,
	string ShortName,
	int Arity,
	string TypeParams,
	string Constraints,
	string ReceiverType,
	string TSelf,
	string StaticReceiverConstraint,
	string StaticForwardTarget,
	EquatableArray<MemberModel> InstanceMembers,
	EquatableArray<MemberModel> StaticMembers,
	EquatableArray<SkippedMember> Skipped
);

internal sealed record MemberModel(
	MemberKind Kind,
	string Name,
	string Accessibility,
	string ReturnType,
	bool ReturnsByRef,
	string TypeParams,
	string Constraints,
	EquatableArray<ParamModel> Params,
	string? GetAcc,
	string? SetAcc,
	bool IsStaticVirtual
);

internal sealed record ParamModel(string Declaration, string CallSite);

internal sealed record SkippedMember(
	string Name,
	string Reason,
	string FilePath,
	int Start,
	int Length,
	int StartLine,
	int StartChar,
	int EndLine,
	int EndChar
);
