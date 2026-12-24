using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

// LeaderboardUI: The leaderboard card showing the top 10 players.
public class LeaderboardUI : MonoBehaviour
{
    public static LeaderboardUI instance;

    public const int Shown = 10;

    // Read a few more than are shown, so a player just outside the top 10 still gets a rank.
    const int Fetched = 50;

    // How long to wait for sign-in before giving up, in real seconds.
    public float connectWait = 8f;

    // How long to wait for the scores themselves, in real seconds.
    public float readWait = 12f;

    static readonly Color Ink = new Color(0.27f, 0.16f, 0.09f);
    static readonly Color Cream = new Color(1f, 0.96f, 0.86f);
    static readonly Color Gold = new Color(1f, 0.78f, 0.25f);

    private LevelEndUI look;
    private GameObject shown;
    private RectTransform list;
    private TMP_Text message;
    private TMP_Text ownLine;

    // Read by the Editor checks.
    public static string lastState = "";

    public bool IsOpen()
    {
        return shown != null;
    }

    void Awake()
    {
        instance = this;
    }

    public void Open()
    {
        GameAudio.PlayClick();
        BuildCard();
        StartCoroutine(Load());
    }

    public void Close()
    {
        GameAudio.PlayClick();
        StopAllCoroutines();
        if (shown != null)
        {
            Destroy(shown);
            shown = null;
        }
    }

    IEnumerator Load()
    {
        SetMessage("LOADING...");
        lastState = "loading";

        OnlineScores.Get();
        float waited = 0f;
        while (!OnlineScores.Ready() && waited < connectWait)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!OnlineScores.Ready())
        {
            SetMessage("NO CONNECTION\nCHECK YOUR INTERNET AND TRY AGAIN");
            lastState = "no connection";
            ShowOwnLine(null);
            yield break;
        }

        bool finished = false;
        List<OnlineScores.Row> rows = null;
        string error = null;
        OnlineScores.FetchTop(Fetched, (r, e) => { rows = r; error = e; finished = true; });
        float asked = 0f;
        while (!finished && asked < readWait)
        {
            asked += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!finished)
        {
            SetMessage("NO CONNECTION\nCHECK YOUR INTERNET AND TRY AGAIN");
            lastState = "no connection";
            ShowOwnLine(null);
            yield break;
        }

        if (rows == null)
        {
            SetMessage("COULD NOT LOAD THE LEADERBOARD\nTRY AGAIN LATER");
            lastState = "error: " + error;
            ShowOwnLine(null);
            yield break;
        }

        if (rows.Count == 0)
        {
            SetMessage("NO SCORES YET\nFINISH A LEVEL TO BE THE FIRST!");
            lastState = "empty";
            ShowOwnLine(null);
            yield break;
        }

        SetMessage("");
        for (int i = 0; i < rows.Count && i < Shown; i++)
        {
            AddRow(i, rows[i]);
        }

        OnlineScores.Row mine = rows.Find(r => r.mine);
        ShowOwnLine(mine);
        lastState = "rows " + Mathf.Min(rows.Count, Shown) + (mine != null ? ", mine at " + mine.rank : ", mine not listed");
    }

    void SetMessage(string text)
    {
        if (message != null)
        {
            message.text = text;
        }
    }

    // Under the list:
    void ShowOwnLine(OnlineScores.Row mine)
    {
        if (ownLine == null) return;

        if (mine != null && mine.rank <= Shown)
        {
            ownLine.text = "";
            return;
        }

        int best = OnlineScores.TotalBest();
        string name = OnlineScores.HasName() ? OnlineScores.PlayerName() : "YOU";
        if (best <= 0)
        {
            ownLine.text = "FINISH A LEVEL TO GET ON THE BOARD";
        }
        else if (mine != null)
        {
            ownLine.text = "YOU: #" + mine.rank + "  " + name + "  " + best;
        }
        else
        {
            ownLine.text = "YOUR BEST: " + name + "  " + best;
        }
    }

    void AddRow(int i, OnlineScores.Row row)
    {
        float y = 216f - i * 48f;
        GameObject go = NewUI("Row" + (i + 1), list);
        Centered(go, new Vector2(0f, y), new Vector2(760f, 46f));

        if (row.mine)
        {
            Image glow = go.AddComponent<Image>();
            glow.color = new Color(Gold.r, Gold.g, Gold.b, 0.35f);
            glow.raycastTarget = false;
        }

        Color text = row.mine ? Gold : Cream;
        Color rankColour = row.rank <= 3 ? Gold : Cream;

        TMP_Text rank = Label("Rank", go.transform, "#" + row.rank, 34, rankColour, new Vector2(-325f, 0f), new Vector2(90f, 46f));
        rank.alignment = TextAlignmentOptions.Left;
        AddRim(rank.gameObject, 2f);

        TMP_Text name = Label("Name", go.transform, row.name + (row.mine ? "  (YOU)" : ""), 34, text, new Vector2(-30f, 0f), new Vector2(500f, 46f));
        name.alignment = TextAlignmentOptions.Left;
        AddRim(name.gameObject, 2f);

        TMP_Text score = Label("Score", go.transform, row.score.ToString(), 36, text, new Vector2(300f, 0f), new Vector2(150f, 46f));
        score.alignment = TextAlignmentOptions.Right;
        AddRim(score.gameObject, 2f);
    }

    // Builds the empty card.
    public RectTransform BuildCard()
    {
        look = GetComponent<LevelEndUI>();
        if (shown != null) DestroyImmediate(shown);

        GameObject dim = NewUI("Leaderboard", transform);
        Stretch(dim.GetComponent<RectTransform>());
        Image dimImage = dim.AddComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, 0.6f);
        dim.transform.SetAsLastSibling();
        shown = dim;

        RectTransform card = Panel("Card", dim.transform, look.cardSprite, Color.white, new Vector2(0f, 0f), new Vector2(900f, 760f));

        RectTransform banner = Panel("Banner", dim.transform, look.insetSprite, Color.white, new Vector2(0f, 370f), new Vector2(560f, 100f));
        TMP_Text bannerText = Label("Title", banner, "LEADERBOARD", 58, Gold, new Vector2(0f, 2f), new Vector2(540f, 90f));
        AddRim(bannerText.gameObject, 3f);

        Label("PageLine", card, "TOP " + Shown + " - YOUR BEST LEVEL 1 + LEVEL 2 SCORES", 28, Ink, new Vector2(0f, 287f), new Vector2(860f, 44f));

        list = Panel("List", card, look.insetSprite, Color.white, new Vector2(0f, -20f), new Vector2(800f, 520f));
        message = Label("Message", list, "", 36, Cream, Vector2.zero, new Vector2(760f, 200f));
        message.lineSpacing = 20f;
        AddRim(message.gameObject, 2.5f);

        ownLine = Label("Own", card, "", 32, Ink, new Vector2(0f, -323f), new Vector2(860f, 44f));

        Button("BackButton", dim.transform, look.buttonSprite, "Back", new Vector2(0f, -450f), Close);

        return card;
    }

    // ---- Small builders, the same as LevelEndUI's ----

    static GameObject NewUI(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        go.transform.SetParent(parent, false);
        return go;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }

    static RectTransform Centered(GameObject go, Vector2 pos, Vector2 size)
    {
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }

    RectTransform Panel(string name, Transform parent, Sprite sprite, Color colour, Vector2 pos, Vector2 size)
    {
        GameObject go = NewUI(name, parent);
        Image image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = colour;
        return Centered(go, pos, size);
    }

    TMP_Text Label(string name, Transform parent, string text, int size, Color colour, Vector2 pos, Vector2 box)
    {
        GameObject go = NewUI(name, parent);
        Centered(go, pos, box);
        TMP_Text label = UIText.Add(go, look.tmpFont, text, size, colour);
        return label;
    }

    static void AddRim(GameObject go, float size)
    {
        UIText.Rim(go, Ink, size);
    }

    void Button(string name, Transform parent, Sprite sprite, string text, Vector2 pos, UnityEngine.Events.UnityAction action)
    {
        RectTransform r = Panel(name, parent, sprite, Color.white, pos, new Vector2(330f, 104f));
        Button button = r.gameObject.AddComponent<Button>();
        button.targetGraphic = r.GetComponent<Image>();
        button.onClick.AddListener(action);

        ColorBlock colours = button.colors;
        colours.pressedColor = new Color(0.8f, 0.75f, 0.68f);
        colours.fadeDuration = 0.05f;
        button.colors = colours;

        TMP_Text label = Label("Text", r, text.ToUpper(), 44, Ink, new Vector2(0f, 2f), new Vector2(310f, 90f));
        UIText.Drop(label.gameObject, new Color(1f, 1f, 1f, 0.5f), new Vector2(0f, -2f));
    }
}
