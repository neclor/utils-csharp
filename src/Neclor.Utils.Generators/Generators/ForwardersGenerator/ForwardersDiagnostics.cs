using Microsoft.CodeAnalysis;

namespace Neclor.Utils.Generators.Forwarders;

internal static class ForwardersDiagnostics {
	private const string Category = "Usage";
	private const string HelpLink = "https://github.com/neclor/utils-csharp#generateforwarders";

	public static readonly DiagnosticDescriptor NotAnInterface = Create(
		"NRFWDGEN001",
		"ForwardersFor needs an interface",
		"'{0}' is not an interface, so no forwarders are generated for it",
		DiagnosticSeverity.Warning
	);

	public static readonly DiagnosticDescriptor NothingToForward = Create(
		"NRFWDGEN002",
		"Nothing to forward",
		"Interface '{0}' has nothing to forward: it must be public or internal and declare public or internal methods, properties or indexers of its own",
		DiagnosticSeverity.Warning
	);

	public static readonly DiagnosticDescriptor AlreadyForwarded = Create(
		"NRFWDGEN003",
		"Forwarders are already generated",
		"Interface '{0}' is marked with [GenerateForwarders], so its forwarders already exist and ForwardersFor is ignored",
		DiagnosticSeverity.Warning
	);

	public static readonly DiagnosticDescriptor NamedMoreThanOnce = Create(
		"NRFWDGEN004",
		"Interface is named more than once",
		"Interface '{0}' is already named by an earlier ForwardersFor, so this one is ignored",
		DiagnosticSeverity.Warning
	);

	public static readonly DiagnosticDescriptor MembersSkipped = Create(
		"NRFWDGEN005",
		"Members cannot be forwarded",
		"These members cannot be forwarded and are skipped: {0}",
		DiagnosticSeverity.Info
	);

	private static DiagnosticDescriptor Create(string id, string title, string message, DiagnosticSeverity severity) => new(
		id,
		title,
		message,
		Category,
		severity,
		isEnabledByDefault: true,
		helpLinkUri: HelpLink
	);
}
