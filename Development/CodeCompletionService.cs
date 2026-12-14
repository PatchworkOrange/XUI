using XUI.Controls;

namespace XUI.Development;

/// <summary>
/// Builds an XCodeEditor completion provider from extracted symbols plus a
/// keyword list: prefix matches rank first, then substring matches (same
/// ranking as the editor's built-in provider), capped at 300 items.
/// </summary>
public static class CodeCompletionService
{
    public static Func<CodeCompletionContext, IEnumerable<CompletionItem>> CreateProvider(
        Func<IReadOnlyList<SourceSymbol>> symbolsSource,
        Func<IEnumerable<string>> keywordsSource)
    {
        return ctx =>
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var items = new List<CompletionItem>();

            foreach (string keyword in keywordsSource())
            {
                if (keyword.Length > 0 && seen.Add(keyword))
                {
                    items.Add(new CompletionItem(keyword, CompletionItemKind.Keyword, "keyword"));
                }
            }

            foreach (var symbol in symbolsSource())
            {
                if (symbol.Name.Length == 0 || !seen.Add(symbol.Name))
                {
                    continue;
                }

                var kind = symbol.Kind switch
                {
                    "Procedure" or "Function" => CompletionItemKind.Function,
                    _ => CompletionItemKind.Text,
                };
                string detail = symbol.Detail.Length > 0 ? symbol.Detail : symbol.Kind;
                items.Add(new CompletionItem(symbol.Name, kind, detail));
            }

            string prefix = ctx.Prefix;
            if (prefix.Length == 0)
            {
                return items.OrderBy(i => i.Text, StringComparer.OrdinalIgnoreCase).Take(300).ToList();
            }

            bool Starts(CompletionItem i) => i.Text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
            return items
                .Where(i => Starts(i) || i.Text.Contains(prefix, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(Starts)
                .ThenBy(i => i.Text, StringComparer.OrdinalIgnoreCase)
                .Take(300)
                .ToList();
        };
    }
}
