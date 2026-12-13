; Unshipped analyzer release
; https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
NRFWDGEN001 | Usage | Warning | ForwardersFor is given a type that is not an interface
NRFWDGEN002 | Usage | Warning | The interface has nothing to forward
NRFWDGEN003 | Usage | Warning | The interface is already marked with GenerateForwarders
NRFWDGEN004 | Usage | Warning | The interface is named by ForwardersFor more than once
NRFWDGEN005 | Usage | Info | Some members cannot be forwarded and are left out
NRGEN001 | Usage | Error | A generator needs C# 15 or later
