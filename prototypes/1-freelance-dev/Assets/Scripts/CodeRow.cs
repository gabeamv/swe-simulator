using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>One visible row of the editor. It is reused for different lines as the file scrolls.</summary>
public class CodeRow : MonoBehaviour, IPointerClickHandler
{
    public EditorScreen editor;
    public Image background;
    public Image flashBar;
    public TextMeshProUGUI number;
    public TextMeshProUGUI code;
    public RawImage squiggle;

    public int LineIndex { get; private set; } = -1;

    static readonly Color MownA = new Color(0.33f, 0.62f, 0.42f, 0.17f);
    static readonly Color MownB = new Color(0.33f, 0.62f, 0.42f, 0.09f);
    static readonly Color Wild = new Color(0.62f, 0.45f, 0.20f, 0.13f);
    static readonly Color ActiveLine = new Color(1f, 0.85f, 0.5f, 0.16f);
    static readonly Color32 White = new Color32(255, 255, 255, 255);

    CodeLine line;
    Color32[] cleanColors;
    string colorsFor;
    char[] buffer = new char[128];
    float drawnSweep = -1;
    bool drawnBug;

    void Awake()
    {
        code.richText = false;
        code.parseCtrlCharacters = false;
        // TextMeshPro calls this each time it rebuilds the letters, right before they are drawn.
        code.OnPreRenderText += PaintLetters;
    }

    public void Bind(CodeLine newLine, int index)
    {
        if (line == newLine) return;
        line = newLine;
        LineIndex = index;
        drawnSweep = -1;
        number.text = (index + 1).ToString();
    }

    public void Refresh(bool active, float charWidth)
    {
        if (line == null) return;

        background.color = line.blank ? Color.clear : active ? ActiveLine : line.done ? (LineIndex % 2 == 0 ? MownA : MownB) : Wild;
        number.color = active ? new Color(1f, 0.85f, 0.5f) : new Color(0.62f, 0.66f, 0.62f, 0.8f);

        // A bright bar wipes across a line when it is finished.
        flashBar.enabled = line.flash > 0.01f;
        if (flashBar.enabled) flashBar.color = new Color(0.75f, 1f, 0.72f, line.flash * line.flash * 0.45f);

        squiggle.gameObject.SetActive(line.hasBug);
        if (line.hasBug)
        {
            float width = line.bugLength * charWidth;
            float left = 1f - line.fixPresses / (float)editor.game.pressesPerBug;   // shrinks while you fix it
            squiggle.rectTransform.anchoredPosition = new Vector2(code.rectTransform.anchoredPosition.x + line.bugStart * charWidth, squiggle.rectTransform.anchoredPosition.y);
            squiggle.rectTransform.sizeDelta = new Vector2(width * Mathf.Clamp(left, 0.15f, 1f), squiggle.rectTransform.sizeDelta.y);
            squiggle.uvRect = new Rect(0, 0, squiggle.rectTransform.sizeDelta.x / 16f, 1);
            float pulse = line.bugAge < 1.5f ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(line.bugAge * 8f)) : 1f;
            squiggle.color = new Color(1f, 0.32f, 0.28f, pulse);
        }

        bool moving = !Mathf.Approximately(drawnSweep, line.shownSweep) || line.flash > 0.01f;
        if (!moving && drawnBug == line.hasBug) return;
        drawnSweep = line.shownSweep;
        drawnBug = line.hasBug;
        Draw();
    }

    // Left of the sweep you see clean code, right of it the old mess.
    void Draw()
    {
        string tidy = line.DoneText;
        if (colorsFor != tidy) { cleanColors = SyntaxColors.For(tidy); colorsFor = tidy; }
        int columns = Mathf.Min(buffer.Length, Mathf.Max(tidy.Length, line.messy.Length));
        for (int c = 0; c < columns; c++)
        {
            string from = c < line.shownSweep ? tidy : line.messy;
            buffer[c] = c < from.Length ? from[c] : ' ';
        }
        code.SetCharArray(buffer, 0, columns);
        code.ForceMeshUpdate();
        code.SetVerticesDirty();
    }

    void PaintLetters(TMP_TextInfo info)
    {
        if (line == null || cleanColors == null) return;
        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo ch = info.characterInfo[i];
            if (!ch.isVisible) continue;
            Color32 color;
            if (ch.index < line.shownSweep && ch.index < cleanColors.Length)
            {
                color = cleanColors[ch.index];
                float fresh = line.done && line.shownSweep >= line.Columns ? line.flash * 0.6f : Mathf.Clamp01(1f - (line.shownSweep - ch.index) / 7f);
                color = Color32.Lerp(color, White, fresh);
            }
            else color = SyntaxColors.Messy;
            Color32[] colors = info.meshInfo[ch.materialReferenceIndex].colors32;
            for (int v = 0; v < 4; v++) colors[ch.vertexIndex + v] = color;
        }
    }

    public void OnPointerClick(PointerEventData eventData) => editor.game.JumpToLine(LineIndex);
}
