using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The second monitor: lists every bug in the file. Click one to jump to it.</summary>
public class BugWatchScreen : MonoBehaviour
{
    public GameManager game;
    public EditorScreen editor;
    public TextMeshProUGUI headline;
    public Button[] rows;
    public TextMeshProUGUI[] labels;
    int[] lineOf;

    void Start()
    {
        lineOf = new int[rows.Length];
        for (int i = 0; i < rows.Length; i++)
        {
            int index = i;
            rows[i].onClick.AddListener(() => editor.ShowLine(lineOf[index]));
        }
    }

    void Update()
    {
        int found = 0;
        bool working = game.CurrentPage == GameManager.Page.Editor && game.Document != null;
        if (working)
        {
            for (int i = 0; i < game.Document.lines.Count && found < rows.Length; i++)
            {
                CodeLine l = game.Document.lines[i];
                if (!l.hasBug) continue;
                lineOf[found] = i;
                string text = "Line " + (i + 1) + "\n<size=75%><alpha=#AA>" + l.clean.Trim().Replace("<", "<noparse><</noparse>");
                if (labels[found].text != text) labels[found].text = text;
                found++;
            }
        }
        for (int i = 0; i < rows.Length; i++) if (rows[i].gameObject.activeSelf != i < found) rows[i].gameObject.SetActive(i < found);
        string head = !working ? "No file open" : found == 0 ? "No bugs" : found == 1 ? "1 bug" : found + " bugs";
        if (headline.text != head) headline.text = head;
        headline.color = found == 0 ? new Color(0.6f, 0.9f, 0.6f) : new Color(1f, 0.5f, 0.42f);
    }
}
