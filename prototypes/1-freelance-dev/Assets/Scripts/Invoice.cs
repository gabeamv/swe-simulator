using UnityEngine;

/// <summary>Turns a finished job into a grade and money. Pure maths, no Unity objects.</summary>
public class Invoice
{
    public string title, client;
    public float coverage;
    public int linesDone, linesTotal, bugsShipped;
    public float timeUsed, timeBudget;
    public int feeForWork, bugPenalty, latePenalty, tip, total, stars;
    public bool rejected;

    public static Invoice Create(Contract contract, float coverage, int linesDone, int linesTotal, int bugs, float timeUsed)
    {
        var inv = new Invoice
        {
            title = contract.title, client = contract.client, coverage = Mathf.Clamp01(coverage),
            linesDone = linesDone, linesTotal = linesTotal, bugsShipped = bugs, timeUsed = timeUsed, timeBudget = contract.timeBudget
        };
        float late = Mathf.Max(0, timeUsed / contract.timeBudget - 1f);         // 0.5 means 50% over the budget

        // Star grade: half for clean lines, the rest for no bugs and being on time.
        float score = 55f * inv.coverage + Mathf.Max(0, 27f - 9f * bugs) * inv.coverage + 18f * (1f - Mathf.Clamp01(late));
        inv.stars = score >= 95 ? 5 : score >= 80 ? 4 : score >= 62 ? 3 : score >= 42 ? 2 : 1;

        inv.rejected = inv.coverage < 0.25f;
        if (inv.rejected) { inv.stars = 1; return inv; }                        // nothing usable, no pay

        inv.feeForWork = Mathf.RoundToInt(contract.pay * inv.coverage);
        inv.bugPenalty = Mathf.Min(inv.feeForWork / 2, Mathf.RoundToInt(contract.pay * 0.08f * bugs));
        inv.latePenalty = Mathf.RoundToInt(inv.feeForWork * Mathf.Min(0.4f, late * 0.4f));
        inv.tip = inv.stars == 5 ? Mathf.RoundToInt(contract.pay * 0.15f) : 0;
        inv.total = Mathf.Max(0, inv.feeForWork - inv.bugPenalty - inv.latePenalty + inv.tip);
        return inv;
    }

    public string ClientComment()
    {
        if (rejected) return "\"This is mostly the same file. We can't pay for it.\"";
        if (stars == 5) return "\"Spotless. We will be telling everyone about you.\"";
        if (stars <= 2) return "\"We were hoping for rather more than this.\"";
        if (bugsShipped > 0) return "\"Nice work, but something odd happens on Tuesdays.\"";
        if (coverage < 0.95f) return "\"Better, though parts of it are still a jungle.\"";
        if (timeUsed > timeBudget) return "\"Lovely code. We had nearly given up waiting.\"";
        return "\"Solid job, thank you.\"";
    }
}
