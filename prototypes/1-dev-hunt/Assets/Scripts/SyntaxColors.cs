using System.Collections.Generic;
using UnityEngine;

/// <summary>Picks a colour for every character of a line of code.</summary>
public static class SyntaxColors
{
    public static readonly Color32 Plain = new Color32(226, 229, 222, 255);
    public static readonly Color32 Keyword = new Color32(255, 146, 108, 255);
    public static readonly Color32 Text = new Color32(170, 220, 120, 255);
    public static readonly Color32 Number = new Color32(214, 160, 255, 255);
    public static readonly Color32 Function = new Color32(110, 205, 255, 255);
    public static readonly Color32 Comment = new Color32(142, 158, 150, 255);
    public static readonly Color32 Symbol = new Color32(255, 212, 120, 255);
    public static readonly Color32 Messy = new Color32(150, 134, 102, 255);

    static readonly HashSet<string> Keywords = new HashSet<string>
        { "const", "let", "function", "return", "if", "else", "for", "of", "new", "true", "false" };

    public static Color32[] For(string s)
    {
        var colors = new Color32[s.Length];
        int i = 0;
        while (i < s.Length)
        {
            char c = s[i];
            int start = i;
            Color32 color;
            if (c == '/' && i + 1 < s.Length && s[i + 1] == '/') { i = s.Length; color = Comment; }
            else if (c == '"')
            {
                i++;
                while (i < s.Length && s[i] != '"') i++;
                i = Mathf.Min(i + 1, s.Length);
                color = Text;
            }
            else if (char.IsDigit(c))
            {
                while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
                color = Number;
            }
            else if (char.IsLetter(c) || c == '_')
            {
                while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_')) i++;
                string word = s.Substring(start, i - start);
                bool call = i < s.Length && s[i] == '(';
                color = Keywords.Contains(word) ? Keyword : call ? Function : word == word.ToUpperInvariant() && word.Length > 1 ? Number : Plain;
            }
            else { i++; color = c == ' ' ? Plain : Symbol; }
            for (int k = start; k < i; k++) colors[k] = color;
        }
        return colors;
    }
}
