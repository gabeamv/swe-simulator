using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Computer task: a camera has corrupted memory. Every row of the dump repeats one value; click the byte that does not fit.
/// Three wrong clicks and the camera locks itself until the next wave.
/// </summary>
public class CameraRepair : MonoBehaviour
{
    public const int Rows = 4, Columns = 8;
    public GameManager game;
    public int mistakesAllowed = 2;

    public int Working { get; private set; } = -1;                 // which camera, or -1
    public int Mistakes { get; private set; }
    public int RowsFixed { get; private set; }
    public readonly string[,] bytes = new string[Rows, Columns];
    public readonly int[] badColumn = new int[Rows];
    public readonly bool[] done = new bool[Rows];

    public void BreakCameras(int count)
    {
        var good = new List<int>();
        for (int i = 0; i < game.cameras.feeds.Length; i++)
        {
            game.cameras.feeds[i].lockedOut = false;
            if (!game.cameras.feeds[i].broken) good.Add(i);
        }
        for (; count > 0 && good.Count > 0; count--)
        {
            int at = Random.Range(0, good.Count);
            game.cameras.feeds[good[at]].broken = true;
            game.Log("camera " + (good[at] + 1) + " (" + game.cameras.feeds[good[at]].name + ") lost its firmware", true);
            good.RemoveAt(at);
        }
        FindWork();
    }

    void FindWork()
    {
        Working = System.Array.FindIndex(game.cameras.feeds, f => f.broken && !f.lockedOut);
        Mistakes = RowsFixed = 0;
        if (Working < 0) return;
        for (int r = 0; r < Rows; r++)
        {
            int value = Random.Range(16, 240);
            badColumn[r] = Random.Range(0, Columns);
            done[r] = false;
            // The wrong byte is a near miss: one of its two digits differs.
            int wrong = value ^ (Random.value < 0.5f ? 1 << Random.Range(0, 4) : 1 << Random.Range(4, 8));
            for (int c = 0; c < Columns; c++) bytes[r, c] = (c == badColumn[r] ? wrong : value).ToString("X2");
        }
    }

    public void Click(int row, int column)
    {
        if (Working < 0 || done[row]) return;
        SecurityCameras.Feed feed = game.cameras.feeds[Working];
        if (column != badColumn[row])
        {
            Mistakes++;
            game.sound.Denied();
            if (Mistakes <= mistakesAllowed) return;
            feed.lockedOut = true;
            game.Log("camera " + (Working + 1) + " locked after bad writes. It stays dark this wave.", true);
            FindWork();
            return;
        }
        done[row] = true;
        bytes[row, column] = bytes[row, (column + 1) % Columns];
        RowsFixed++;
        game.sound.Snap();
        if (RowsFixed < Rows) return;
        feed.broken = false;
        game.TasksDone++;
        game.sound.Done();
        game.Log("camera " + (Working + 1) + " (" + feed.name + ") is back");
        FindWork();
    }
}
