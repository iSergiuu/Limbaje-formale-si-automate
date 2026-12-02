namespace Expr.Core;

public record DerivationStep(
    int StepNumber,
    string BeforeHighlighted,
    string HighlightedSymbol,
    string AfterHighlighted,
    string SententialForm,
    string RuleApplied,
    ParseNode? ExpandedNode
);

public static class DerivationBuilder
{
    public static List<DerivationStep> BuildLeftmostDerivation(ParseNode root)
    {
        var steps = new List<DerivationStep>();
        var currentNodes = new List<ParseNode> { root };
        int stepNum = 1;

        while (true)
        {
            int idx = currentNodes.FindIndex(n => !n.IsTerminal);
            if (idx == -1)
            {
                // Pasul final (doar terminale)
                string finalForm = string.Join(" ", currentNodes.Select(n => n.Symbol));
                steps.Add(new DerivationStep(stepNum, finalForm, "", "", finalForm, "doar terminale: derivarea s-a încheiat", null));
                break;
            }

            var nodeToExpand = currentNodes[idx];
            string before = idx > 0 ? string.Join(" ", currentNodes.Take(idx).Select(n => n.Symbol)) + " " : "";
            string highlighted = nodeToExpand.Symbol;
            string after = idx + 1 < currentNodes.Count ? " " + string.Join(" ", currentNodes.Skip(idx + 1).Select(n => n.Symbol)) : "";
            string fullForm = string.Join(" ", currentNodes.Select(n => n.Symbol));
            string rule = nodeToExpand.GetRuleDescription();

            steps.Add(new DerivationStep(stepNum++, before, highlighted, after, fullForm, rule, nodeToExpand));

            // Înlocuim cel mai din stânga neterminal cu copiii săi
            currentNodes.RemoveAt(idx);
            currentNodes.InsertRange(idx, nodeToExpand.Children);
        }

        return steps;
    }
}