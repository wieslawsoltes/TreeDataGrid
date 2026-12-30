using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace TreeDataGrid.Tools.ApiAudit;

/// <summary>
/// Maps explicit framework-owned namespace roots, never constant values or
/// substrings of another namespace. Raw inventories are stored independently.
/// </summary>
internal static class ApiNameNormalizer
{
    public static IReadOnlyDictionary<string, string> Mappings { get; } =
        new ReadOnlyDictionary<string, string>(new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["TreeDataGrid.Controls.A"] = "UI.Controls",
            ["TreeDataGrid.Controls.Uno"] = "UI.Controls",
            ["TreeDataGrid.Controls.A.Data.Core.Parsers"] = "UI.Data.Core.Parsers",
            ["TreeDataGrid.Controls.Uno.Data.Core.Parsers"] = "UI.Data.Core.Parsers",
            ["TreeDataGrid.Controls.A.Experimental.Data"] = "UI.Experimental.Data",
            ["TreeDataGrid.Controls.Uno.Experimental.Data"] = "UI.Experimental.Data",
        });
    private static readonly (string From, string To)[] Prefixes = Mappings
        .OrderByDescending(pair => pair.Key.Length)
        .Select(pair => (pair.Key + ".", pair.Value + ".")).ToArray();

    public static string Normalize(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        StringBuilder? result = null;
        var copied = 0;
        for (var index = 0; index < value.Length;)
        {
            if (value[index] is '"' or '\'')
            {
                index = SkipLiteral(value, index);
                continue;
            }
            var replaced = false;
            if (value[index] == 'T' && IsRootBoundary(value, index))
            {
                foreach (var (from, to) in Prefixes)
                {
                    if (!value.AsSpan(index).StartsWith(from.AsSpan(), StringComparison.Ordinal)) continue;
                    result ??= new StringBuilder(value.Length);
                    result.Append(value, copied, index - copied).Append(to);
                    index += from.Length;
                    copied = index;
                    replaced = true;
                    break;
                }
            }
            if (!replaced) ++index;
        }
        return result is null ? value : result.Append(value, copied, value.Length - copied).ToString();
    }

    private static bool IsRootBoundary(string text, int index)
    {
        if (index == 0) return true;
        var previous = text[index - 1];
        if (previous is '.' or '@' || previous == '_' || char.IsLetterOrDigit(previous)) return false;
        return char.GetUnicodeCategory(previous) is not (
            UnicodeCategory.LetterNumber or UnicodeCategory.NonSpacingMark or
            UnicodeCategory.SpacingCombiningMark or UnicodeCategory.ConnectorPunctuation or
            UnicodeCategory.Format or UnicodeCategory.Surrogate);
    }

    private static int SkipLiteral(string text, int start)
    {
        var quote = text[start];
        var verbatim = quote == '"' && start > 0 && text[start - 1] == '@';
        // Roslyn's metadata display and JSON use ordinary escaped literals.
        // Preserve verbatim spellings too. Unclosed values are copied intact,
        // never searched for namespace candidates inside a damaged literal.
        for (var index = start + 1; index < text.Length; ++index)
        {
            if (!verbatim && text[index] == '\\') { ++index; continue; }
            if (text[index] != quote) continue;
            if (verbatim && index + 1 < text.Length && text[index + 1] == quote) { ++index; continue; }
            return index + 1;
        }
        return text.Length;
    }

    internal static int RunChecks()
    {
        var cases = new (string Input, string Expected)[]
        {
            ("TreeDataGrid.Controls.A.TreeDataGrid", "UI.Controls.TreeDataGrid"),
            ("TreeDataGrid.Controls.Uno.TreeDataGrid", "UI.Controls.TreeDataGrid"),
            ("T:TreeDataGrid.Controls.A.Models.TreeDataGrid.ColumnList`1", "T:UI.Controls.Models.TreeDataGrid.ColumnList`1"),
            ("global::TreeDataGrid.Controls.Uno.TreeDataGrid", "global::UI.Controls.TreeDataGrid"),
            ("System.Tuple<TreeDataGrid.Controls.A.A, TreeDataGrid.Controls.Uno.B>", "System.Tuple<UI.Controls.A, UI.Controls.B>"),
            ("Other.TreeDataGrid.Controls.A.A", "Other.TreeDataGrid.Controls.A.A"),
            ("MyTreeDataGrid.Controls.A.A", "MyTreeDataGrid.Controls.A.A"),
            ("_TreeDataGrid.Controls.Uno.A", "_TreeDataGrid.Controls.Uno.A"),
            ("\u03bbTreeDataGrid.Controls.Uno.A", "\u03bbTreeDataGrid.Controls.Uno.A"),
            ("\u0301TreeDataGrid.Controls.A.A", "\u0301TreeDataGrid.Controls.A.A"),
            ("@TreeDataGrid.Controls.A.A", "@TreeDataGrid.Controls.A.A"),
            ("TreeDataGrid.Controls.AExtra.A", "TreeDataGrid.Controls.AExtra.A"),
            ("public string TreeDataGrid.Controls.Uno.A.Value = \"TreeDataGrid.Controls.A.A\"", "public string UI.Controls.A.Value = \"TreeDataGrid.Controls.A.A\""),
            ("\"TreeDataGrid.Controls.A.A\\\" TreeDataGrid.Controls.Uno.B\" TreeDataGrid.Controls.Uno.C", "\"TreeDataGrid.Controls.A.A\\\" TreeDataGrid.Controls.Uno.B\" UI.Controls.C"),
            ("@\"TreeDataGrid.Controls.A.A\"\"TreeDataGrid.Controls.Uno.B\" TreeDataGrid.Controls.Uno.C", "@\"TreeDataGrid.Controls.A.A\"\"TreeDataGrid.Controls.Uno.B\" UI.Controls.C"),
            ("'\\\'' TreeDataGrid.Controls.Uno.A", "'\\\'' UI.Controls.A"),
            ("\"TreeDataGrid.Controls.Uno.A", "\"TreeDataGrid.Controls.Uno.A"),
            ("constant=\"TreeDataGrid.Controls.Uno.DataFormat\"", "constant=\"TreeDataGrid.Controls.Uno.DataFormat\""),
            ("typeof(TreeDataGrid.Controls.A.Experimental.Data.TypedBinding<T>)", "typeof(UI.Experimental.Data.TypedBinding<T>)"),
            ("T:TreeDataGrid.Controls.Uno.Data.Core.Parsers.ExpressionChainVisitor`1", "T:UI.Data.Core.Parsers.ExpressionChainVisitor`1"),
            ("TreeDataGrid.Abstractions.IndexPath", "TreeDataGrid.Abstractions.IndexPath"),
        };
        var checks = 0;
        foreach (var (input, expected) in cases)
        {
            Check(Normalize(input) == expected, "literal/boundary case " + checks);
            if (input == expected) Check(ReferenceEquals(input, Normalize(input)), "unchanged reference " + checks);
            Check(Normalize(Normalize(input)) == expected, "idempotence " + checks);
        }
        // Read real compiler symbols too. Matching member/type names cannot
        // disguise differing namespace-looking string constants or defaults.
        var first = CreateSymbols("TreeDataGrid.Controls.A", "TreeDataGrid.Controls.A.Token");
        var second = CreateSymbols("TreeDataGrid.Controls.Uno", "TreeDataGrid.Controls.Uno.Token");
        var identicalValue = CreateSymbols("TreeDataGrid.Controls.Uno", "TreeDataGrid.Controls.A.Token");
        Check(Normalize(first.Type) == Normalize(second.Type), "framework type names normalize");
        Check(Normalize(first.Field) != Normalize(second.Field), "different string constants remain different");
        Check(Normalize(first.Method) != Normalize(second.Method), "different optional defaults remain different");
        Check(Normalize(first.Field) == Normalize(identicalValue.Field), "identical string constants remain comparable");
        Check(Normalize(first.Method) == Normalize(identicalValue.Method), "identical optional defaults remain comparable");
        Console.WriteLine("UNO_API_NORMALIZATION_CHECKS_PASSED=" + checks);
        return checks;

        void Check(bool success, string name)
        {
            if (!success) throw new InvalidOperationException("API normalization regression: " + name);
            ++checks;
        }
    }

    private static (string Type, string Field, string Method) CreateSymbols(string ns, string literal)
    {
        var source = "namespace " + ns + " { public class Probe { public const string Token = \"" +
            literal + "\"; public void Run(string token = \"" + literal + "\") { } } }";
        var references = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(path => MetadataReference.CreateFromFile(path));
        var compilation = CSharpCompilation.Create("NormalizerFixture" + ns.Replace(".", "_"),
            [CSharpSyntaxTree.ParseText(source)], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var errors = compilation.GetDiagnostics().Where(item => item.Severity == DiagnosticSeverity.Error).ToArray();
        if (errors.Length != 0) throw new InvalidOperationException(string.Join("\n", errors.Select(item => item.ToString())));
        var type = compilation.GetTypeByMetadataName(ns + ".Probe")!;
        var format = new SymbolDisplayFormat(
            typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
            memberOptions: SymbolDisplayMemberOptions.IncludeContainingType | SymbolDisplayMemberOptions.IncludeType |
                SymbolDisplayMemberOptions.IncludeParameters | SymbolDisplayMemberOptions.IncludeConstantValue,
            parameterOptions: SymbolDisplayParameterOptions.IncludeType | SymbolDisplayParameterOptions.IncludeName |
                SymbolDisplayParameterOptions.IncludeDefaultValue);
        return (type.ToDisplayString(format), type.GetMembers("Token").Single().ToDisplayString(format),
            type.GetMembers("Run").Single().ToDisplayString(format));
    }
}
