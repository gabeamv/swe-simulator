using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>One line of the file: how it looks messy, how it looks clean, and how much of it is tidied.</summary>
public class CodeLine
{
    public string clean;
    public string messy;
    public bool blank;

    public float sweep;        // how many columns the player has tidied
    public float shownSweep;   // the same, but eased, so the screen looks smooth
    public bool done;
    public float flash;        // 1 right after something nice happened, fades to 0

    public bool hasBug;
    public string buggy;       // the line with a mistake in it
    public int bugStart, bugLength;
    public int fixPresses;
    public float bugAge;

    public int Columns => Mathf.Max(clean.Length, messy.Length);
    public string DoneText => hasBug ? buggy : clean;
}

public class CodeTest
{
    public string name;
    public int firstLine, lastLine;
    public enum State { NotRun, Running, Passed, Failed }
    public State state;
    public int failedLine = -1;
}

public enum TypeResult { Nothing, Typed, LineDone, BugTyped, BugFixed }

/// <summary>
/// The file being worked on. This is the "lawn": messy lines are long grass, clean lines are mown.
/// It has no Unity objects in it, only the rules.
/// </summary>
public class CodeDocument
{
    public readonly List<CodeLine> lines = new List<CodeLine>();
    public readonly List<CodeTest> tests = new List<CodeTest>();
    public int activeLine;
    int resumeLine = -1;
    readonly System.Random rng;

    public CodeDocument(Contract contract, int seed)
    {
        rng = new System.Random(seed);
        int blockStart = 0, testIndex = 0;
        string[] source = contract.code.Replace("\r", "").Split('\n');
        for (int i = 0; i < source.Length; i++)
        {
            string text = source[i].TrimEnd();
            bool blank = text.Length == 0;
            lines.Add(new CodeLine { clean = text, messy = blank ? "" : MakeMessy(text), blank = blank, done = blank });

            // Every block of code between empty lines gets one test.
            if (blank || i == source.Length - 1)
            {
                string testName = testIndex < contract.testNames.Length ? contract.testNames[testIndex] : "block " + (testIndex + 1);
                tests.Add(new CodeTest { name = testName, firstLine = blockStart, lastLine = blank ? i - 1 : i });
                blockStart = i + 1;
                testIndex++;
            }
        }
        activeLine = NextMessyLine(0);
    }

    public int LinesToDo { get { int n = 0; foreach (var l in lines) if (!l.blank) n++; return n; } }
    public int LinesDone { get { int n = 0; foreach (var l in lines) if (!l.blank && l.done) n++; return n; } }
    public int BugCount { get { int n = 0; foreach (var l in lines) if (l.hasBug) n++; return n; } }

    /// <summary>How much of the file is tidied, 0 to 1. Half-finished lines count for half.</summary>
    public float Coverage
    {
        get
        {
            float all = 0, tidy = 0;
            foreach (var l in lines)
            {
                if (l.blank) continue;
                all += l.Columns;
                tidy += l.done ? l.Columns : Mathf.Min(l.sweep, l.Columns);
            }
            return all <= 0 ? 1 : tidy / all;
        }
    }

    public bool ActiveLineHasBug => activeLine >= 0 && lines[activeLine].hasBug;

    /// <summary>One key press. Tidies some columns, or works on a bug if the caret is on one.</summary>
    public TypeResult Type(float columns, int pressesPerBug)
    {
        if (activeLine < 0) return TypeResult.Nothing;
        CodeLine line = lines[activeLine];

        if (line.hasBug)
        {
            line.fixPresses++;
            if (line.fixPresses < pressesPerBug) return TypeResult.BugTyped;
            line.hasBug = false;
            line.flash = 1f;
            activeLine = resumeLine >= 0 && !lines[resumeLine].done ? resumeLine : NextMessyLine(activeLine);
            resumeLine = -1;
            return TypeResult.BugFixed;
        }

        if (line.done) { activeLine = NextMessyLine(activeLine); return TypeResult.Nothing; }

        line.sweep += columns;
        // Indentation is free, so the caret never crawls through empty space.
        while (line.sweep < line.Columns && IsSpace(line.clean, (int)line.sweep) && IsSpace(line.messy, (int)line.sweep)) line.sweep += 1f;
        if (line.sweep < line.Columns) return TypeResult.Typed;

        line.sweep = line.Columns;
        line.done = true;
        line.flash = 1f;
        activeLine = NextMessyLine(activeLine);
        return TypeResult.LineDone;
    }

    static bool IsSpace(string s, int i) => i >= s.Length || s[i] == ' ';

    /// <summary>Move the caret to a line that still needs work. Returns false if the line is fine already.</summary>
    public bool JumpTo(int index)
    {
        if (index < 0 || index >= lines.Count) return false;
        CodeLine line = lines[index];
        if (!line.hasBug && line.done) return false;
        if (line.hasBug && activeLine >= 0 && !lines[activeLine].hasBug) resumeLine = activeLine;
        activeLine = index;
        return true;
    }

    /// <summary>Finds the closest bug between two lines, or -1.</summary>
    public int NearestBug(int from, int to)
    {
        int best = -1, bestDistance = int.MaxValue, here = activeLine < 0 ? to : activeLine;
        for (int i = Mathf.Max(0, from); i <= Mathf.Min(lines.Count - 1, to); i++)
        {
            if (!lines[i].hasBug || i == activeLine) continue;
            int d = Mathf.Abs(i - here);
            if (d < bestDistance) { bestDistance = d; best = i; }
        }
        return best;
    }

    /// <summary>A bug lands on a line that was tidied recently. Returns the line, or -1 if there was no room.</summary>
    public int SpawnBug()
    {
        var candidates = new List<int>();
        int here = activeLine < 0 ? lines.Count : activeLine;
        for (int i = 0; i < lines.Count; i++)
        {
            CodeLine l = lines[i];
            if (l.done && !l.blank && !l.hasBug && i != activeLine && Mathf.Abs(here - i) <= 10 && l.clean.Trim().Length > 5 && !l.clean.StartsWith("//")) candidates.Add(i);
        }
        if (candidates.Count == 0) return -1;
        int pick = candidates[rng.Next(candidates.Count)];
        CodeLine line = lines[pick];
        MakeBuggy(line);
        line.hasBug = true;
        line.fixPresses = 0;
        line.bugAge = 0;
        return pick;
    }

    int NextMessyLine(int from)
    {
        for (int step = 0; step < lines.Count; step++)
        {
            int i = (from + step) % lines.Count;
            if (!lines[i].done) return i;
        }
        return -1;
    }

    /// <summary>Checks one test against the lines it covers.</summary>
    public void Evaluate(CodeTest test)
    {
        test.failedLine = -1;
        for (int i = test.firstLine; i <= test.lastLine; i++)
            if (lines[i].hasBug || !lines[i].done) { test.failedLine = i; break; }
        test.state = test.failedLine < 0 ? CodeTest.State.Passed : CodeTest.State.Failed;
    }

    // ---------- making tidy code look terrible ----------

    static readonly string[] Grumbles = { " //??", " // TODO", " // why", " ;;", " //tmp", " // dont touch", " //FIXME", " // x2" };
    static readonly string[] BadNames = { "tmp", "x2", "thing", "foo", "data1", "stuff", "aa", "val_", "obj9" };

    string MakeMessy(string clean)
    {
        string body = clean.Trim();
        var sb = new StringBuilder();
        sb.Append(' ', rng.Next(0, 9));
        int i = 0;
        while (i < body.Length)
        {
            char c = body[i];
            if (char.IsLetter(c))
            {
                int start = i;
                while (i < body.Length && (char.IsLetterOrDigit(body[i]) || body[i] == '_')) i++;
                string word = body.Substring(start, i - start);
                sb.Append(word.Length > 4 && rng.NextDouble() < 0.4 ? BadNames[rng.Next(BadNames.Length)] : word);
                continue;
            }
            if (c == ' ')
            {
                double roll = rng.NextDouble();
                // Spaces between two words must stay, the others may vanish or multiply.
                bool needed = i > 0 && i + 1 < body.Length && char.IsLetterOrDigit(body[i - 1]) && char.IsLetterOrDigit(body[i + 1]);
                if (roll < 0.2) sb.Append("   ");
                else if (needed || roll > 0.65) sb.Append(' ');
                i++;
                continue;
            }
            sb.Append(c == '"' ? '\'' : c);
            i++;
        }
        if (rng.NextDouble() < 0.4) sb.Append(Grumbles[rng.Next(Grumbles.Length)]);
        string messy = sb.ToString();
        return messy.Length > 58 ? messy.Substring(0, 58) : messy;
    }

    static readonly string[,] Mistakes =
    {
        { "===", "=" }, { ">=", "=>" }, { "&&", "&" }, { "||", "|" }, { " < ", " > " }, { " > ", " < " }, { " - ", " + " }, { " + ", " - " },
        { " * ", " / " }, { "return", "retrun" }, { "const", "cosnt" }, { "function", "funtcion" }, { "if (", "if ((" }, { "for (", "fro (" }, { "let ", "elt " }
    };

    void MakeBuggy(CodeLine line)
    {
        string s = line.clean;
        for (int m = 0; m < Mistakes.GetLength(0); m++)
        {
            int at = s.IndexOf(Mistakes[m, 0], System.StringComparison.Ordinal);
            if (at < 0) continue;
            line.buggy = s.Substring(0, at) + Mistakes[m, 1] + s.Substring(at + Mistakes[m, 0].Length);
            line.bugStart = at;
            line.bugLength = Mathf.Max(3, Mistakes[m, 1].Length);
            return;
        }
        // Nothing obvious to break: swap two letters in the middle of the line.
        int first = s.Length - s.TrimStart().Length;
        int mid = Mathf.Clamp((first + s.Length) / 2, first + 1, s.Length - 2);
        char[] letters = s.ToCharArray();
        (letters[mid], letters[mid + 1]) = (letters[mid + 1], letters[mid]);
        line.buggy = new string(letters);
        line.bugStart = Mathf.Max(first, mid - 2);
        line.bugLength = 6;
    }
}
