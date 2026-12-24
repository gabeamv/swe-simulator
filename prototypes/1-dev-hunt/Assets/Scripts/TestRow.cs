using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>One test in the side panel. Click a failed one to jump to the line that broke it.</summary>
public class TestRow : MonoBehaviour, IPointerClickHandler
{
    public Image dot;
    public Image background;
    public TextMeshProUGUI label;
    public TextMeshProUGUI result;
    [System.NonSerialized] public EditorScreen editor;
    CodeTest test;

    public void Show(CodeTest t)
    {
        test = t;
        if (label.text != t.name) label.text = t.name;
        switch (t.state)
        {
            case CodeTest.State.Passed: Set(new Color(0.52f, 0.85f, 0.5f), "pass", 0.04f); break;
            case CodeTest.State.Failed: Set(new Color(1f, 0.42f, 0.36f), "line " + (t.failedLine + 1), 0.13f); break;
            case CodeTest.State.Running: Set(new Color(1f, 0.8f, 0.4f), "...", 0.08f); break;
            default: Set(new Color(0.5f, 0.55f, 0.53f), "", 0.04f); break;
        }
    }

    void Set(Color color, string text, float backgroundAlpha)
    {
        dot.color = color;
        result.color = color;
        if (result.text != text) result.text = text;
        background.color = new Color(color.r, color.g, color.b, backgroundAlpha);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (test != null && test.state == CodeTest.State.Failed) editor.ShowLine(test.failedLine);
    }
}
