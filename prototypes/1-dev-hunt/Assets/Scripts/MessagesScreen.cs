using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>The upright second monitor: messages from the contact and the log of the house.</summary>
public class MessagesScreen : MonoBehaviour
{
    public GameManager game;
    public TextMeshProUGUI contactText, logText;

    readonly List<string> log = new List<string>();
    public string LastContact { get; private set; } = "";

    public void Contact(string text)
    {
        LastContact = text;
        contactText.text = text;
        game.sound.Message();
        game.hud.Subtitle("WREN: " + text);
    }

    public void System(string text)
    {
        log.Add("<color=#859a8f>" + game.computer.clock.text + "</color>  " + text);
        if (log.Count > 9) log.RemoveAt(0);
        logText.text = string.Join("\n", log);
        if (!game.player.Seated) game.hud.Subtitle(text);
    }
}
