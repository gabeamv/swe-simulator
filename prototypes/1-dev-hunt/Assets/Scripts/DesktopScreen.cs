using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Everything on the monitor except the editor: job board, gear shop, invoice, end of the day.</summary>
public class DesktopScreen : MonoBehaviour
{
    [Serializable]
    public class JobCard
    {
        public TextMeshProUGUI title, client, blurb, pay, time, size;
        public Button accept;
        public TextMeshProUGUI acceptLabel;
        public GameObject doneOverlay;
        public Image[] stars;
    }

    [Serializable]
    public class GearCard
    {
        public Button buy;
        public TextMeshProUGUI label;
    }

    public GameManager game;
    public GameObject jobPage, editorPage, invoicePage, gearPage, dayPage;
    public TextMeshProUGUI moneyText, keysText;
    public Button jobsTab, gearTab;
    public GameObject tabs;

    [Header("Job board")]
    public JobCard[] cards;

    [Header("Gear")]
    public GearCard keyboardCard;
    public GearCard monitorCard;

    [Header("Invoice")]
    public TextMeshProUGUI invoiceTitle;
    public TextMeshProUGUI invoiceClient, invoiceLabels, invoiceNotes, invoiceAmounts, invoiceTotal, invoiceComment, nextLabel;
    public Image[] invoiceStars;
    public Button nextButton, invoiceGearButton;

    [Header("End of the day")]
    public TextMeshProUGUI dayText;
    public TextMeshProUGUI dayTotal;
    public Image[] dayStars;
    public Button newDayButton;

    static readonly Color StarOn = new Color(1f, 0.78f, 0.28f), StarOff = new Color(1f, 1f, 1f, 0.12f);

    void Start()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;                       // each button remembers its own number
            cards[i].accept.onClick.AddListener(() => game.StartContract(index));
        }
        jobsTab.onClick.AddListener(game.NextJob);
        gearTab.onClick.AddListener(game.OpenGear);
        keyboardCard.buy.onClick.AddListener(() => { game.BuyKeyboard(); Refresh(); });
        monitorCard.buy.onClick.AddListener(() => { game.BuySecondMonitor(); Refresh(); });
        nextButton.onClick.AddListener(game.NextJob);
        invoiceGearButton.onClick.AddListener(game.OpenGear);
        newDayButton.onClick.AddListener(game.Restart);
        game.PageChanged += Refresh;
        Refresh();
    }

    void OnDestroy() => game.PageChanged -= Refresh;

    void Refresh()
    {
        GameManager.Page page = game.CurrentPage;
        jobPage.SetActive(page == GameManager.Page.JobBoard);
        editorPage.SetActive(page == GameManager.Page.Editor);
        invoicePage.SetActive(page == GameManager.Page.Invoice);
        gearPage.SetActive(page == GameManager.Page.Gear);
        dayPage.SetActive(page == GameManager.Page.DayDone);
        tabs.SetActive(page == GameManager.Page.JobBoard || page == GameManager.Page.Gear);
        jobsTab.image.color = new Color(1, 1, 1, page == GameManager.Page.JobBoard ? 0.18f : 0.05f);
        gearTab.image.color = new Color(1, 1, 1, page == GameManager.Page.Gear ? 0.18f : 0.05f);
        moneyText.text = "$" + game.Money;
        keysText.text = page == GameManager.Page.Editor ? "Letters  write     Click or Enter  go to a bug     Tab  stand up     Esc  pause" : "";

        if (page == GameManager.Page.JobBoard) ShowJobs();
        if (page == GameManager.Page.Gear) ShowGear();
        if (page == GameManager.Page.Invoice) StartCoroutine(ShowInvoice(game.LastInvoice));
        if (page == GameManager.Page.DayDone) ShowDay();
    }

    void ShowJobs()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            Contract c = game.contracts[i];
            JobCard card = cards[i];
            card.title.text = c.title;
            card.client.text = c.client;
            card.blurb.text = c.blurb;
            card.size.text = c.size + " job  ·  " + c.code.Split('\n').Length + " lines";
            card.pay.text = "$" + c.pay;
            card.time.text = Hud.Clock(c.timeBudget);
            card.accept.gameObject.SetActive(!c.finished);
            card.doneOverlay.SetActive(c.finished);
            PaintStars(card.stars, c.finished ? c.stars : 0);
        }
    }

    void ShowGear()
    {
        ShowPrice(keyboardCard, game.HasKeyboard, game.keyboardPrice);
        ShowPrice(monitorCard, game.HasSecondMonitor, game.monitorPrice);
    }

    void ShowPrice(GearCard card, bool owned, int price)
    {
        card.buy.interactable = !owned && game.Money >= price;
        card.buy.image.color = card.buy.interactable ? new Color(1f, 0.77f, 0.36f) : new Color(0.62f, 0.72f, 0.68f);
        card.label.color = card.buy.interactable ? new Color(0.15f, 0.18f, 0.17f) : Color.white;
        card.label.text = owned ? "On your desk" : game.Money >= price ? "Buy for $" + price : "$" + price + "  (you have $" + game.Money + ")";
    }

    IEnumerator ShowInvoice(Invoice inv)
    {
        invoiceTitle.text = inv.title;
        invoiceClient.text = "Billed to " + inv.client;
        invoiceComment.text = "";
        PaintStars(invoiceStars, 0);
        nextLabel.text = game.AllJobsFinished ? "Finish the day" : "Next job";

        string[] labels = { "Lines tidied", "Bugs shipped", "Time taken", "Five-star tip" };
        string[] notes =
        {
            inv.linesDone + " of " + inv.linesTotal + "  (" + Mathf.FloorToInt(inv.coverage * 100 + 0.001f) + "%)",
            inv.bugsShipped == 0 ? "none" : inv.bugsShipped.ToString(),
            Hud.Clock(inv.timeUsed) + " of " + Hud.Clock(inv.timeBudget),
            inv.tip > 0 ? "well earned" : "-"
        };
        string[] amounts = { "$" + inv.feeForWork, Minus(inv.bugPenalty), Minus(inv.latePenalty), inv.tip > 0 ? "+$" + inv.tip : "$0" };

        // Lines appear one by one, like a receipt being printed.
        string l = "", n = "", a = "";
        invoiceLabels.text = invoiceNotes.text = invoiceAmounts.text = "";
        invoiceTotal.text = "$0";
        yield return new WaitForSeconds(0.5f);
        for (int i = 0; i < labels.Length; i++)
        {
            l += labels[i] + "\n"; n += notes[i] + "\n"; a += amounts[i] + "\n";
            invoiceLabels.text = l; invoiceNotes.text = n; invoiceAmounts.text = a;
            game.sound.ReceiptLine();
            yield return new WaitForSeconds(0.32f);
        }
        for (float t = 0; t < 1; t += Time.deltaTime / 0.8f)
        {
            invoiceTotal.text = "$" + Mathf.RoundToInt(inv.total * Mathf.SmoothStep(0, 1, t));
            yield return null;
        }
        invoiceTotal.text = "$" + inv.total;
        for (int s = 0; s < inv.stars; s++)
        {
            invoiceStars[s].color = StarOn;
            game.sound.Star(s);
            for (float t = 0; t < 1; t += Time.deltaTime / 0.25f)
            {
                invoiceStars[s].transform.localScale = Vector3.one * (1f + 0.5f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            invoiceStars[s].transform.localScale = Vector3.one;
        }
        invoiceComment.text = inv.ClientComment();
    }

    static string Minus(int amount) => amount > 0 ? "-$" + amount : "$0";

    void ShowDay()
    {
        int sum = 0;
        string text = "";
        foreach (Contract c in game.contracts)
        {
            sum += c.stars;
            text += c.title + "   " + c.stars + " / 5\n";
        }
        int average = Mathf.RoundToInt(sum / (float)game.contracts.Length);
        dayText.text = text;
        dayTotal.text = "$" + game.EarnedToday + " earned today";
        PaintStars(dayStars, average);
    }

    static void PaintStars(Image[] stars, int count)
    {
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].color = i < count ? StarOn : StarOff;
            stars[i].transform.localScale = Vector3.one;
        }
    }
}
