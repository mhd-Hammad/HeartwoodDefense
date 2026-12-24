using UnityEngine;
using TMPro;
using UnityEngine.UI;

// InstructionsUI: The name page and the how-to-play cards.
public class InstructionsUI : MonoBehaviour
{
    public static InstructionsUI instance;

    [Header("Pictures not on the end card")]
    public Sprite spawnSprite;  // the skull pin enemies walk out from
    public Sprite leakSprite;   // the "!!" warning shown when one gets through

    [Header("Behaviour")]
    public bool showOnStart = true;

    // True once the card has been shown in this run of the game.
    public static bool shownThisLaunch = false;

    static readonly Color Ink = new Color(0.27f, 0.16f, 0.09f);
    static readonly Color Cream = new Color(1f, 0.96f, 0.86f);
    static readonly Color Gold = new Color(1f, 0.78f, 0.25f);
    static readonly Color Blood = new Color(0.86f, 0.27f, 0.22f);

    const int PageCount = 3;

    private GameObject shown;
    private int page = 0;
    private LevelEndUI look;
    private TMP_InputField nameField;

    // The page before page 1 that asks for the player's name.
    public const int NamePage = -1;

    public bool IsOpen()
    {
        return shown != null;
    }

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        if (showOnStart && !shownThisLaunch)
        {
            shownThisLaunch = true;
            Open(true);
        }
    }

    // askName:
    public void Open(bool askName = false)
    {
        page = askName && !OnlineScores.HasName() ? NamePage : 0;
        Time.timeScale = 0f;
        BuildPage(page);
    }

    public void Next()
    {
        GameAudio.PlayClick();

        if (page == NamePage)
        {
            OnlineScores.SetName(nameField != null ? nameField.text : "");
            page = 0;
            BuildPage(page);
            return;
        }

        if (page >= PageCount - 1)
        {
            Close();
            return;
        }

        page = page + 1;
        BuildPage(page);
    }

    public void Skip()
    {
        GameAudio.PlayClick();

        // Skipping the name still shows the pages, with a guest name on the leaderboard.
        if (page == NamePage)
        {
            OnlineScores.SetName(OnlineScores.GuestName());
            page = 0;
            BuildPage(page);
            return;
        }

        Close();
    }

    void Close()
    {
        if (shown != null)
        {
            Destroy(shown);
            shown = null;
        }

        Time.timeScale = 1f;
    }

    // Builds one page and returns it.
    public RectTransform BuildPage(int index)
    {
        if (shown != null)
        {
            DestroyImmediate(shown);
        }

        look = GetComponent<LevelEndUI>();
        nameField = null;

        if (index == NamePage)
        {
            return BuildNamePage();
        }

        // Full-screen dim.
        GameObject dim = NewUI("Instructions", transform);
        Stretch(dim.GetComponent<RectTransform>());
        Image dimImage = dim.AddComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, 0.6f);
        dim.transform.SetAsLastSibling();
        shown = dim;

        RectTransform card = Panel("Card", dim.transform, look.cardSprite, Color.white, new Vector2(0f, 10f), new Vector2(1240f, 640f));

        // A dark banner across the top edge, like the end cards' insets.
        RectTransform banner = Panel("Banner", dim.transform, look.insetSprite, Color.white, new Vector2(0f, 330f), new Vector2(560f, 100f));
        TMP_Text bannerText = Label("Title", banner, "INSTRUCTIONS", 58, Gold, new Vector2(0f, 2f), new Vector2(540f, 90f));
        AddRim(bannerText.gameObject, 3f);

        if (index == 0)
        {
            Heading(card, "OBJECTIVE", "PROTECT THE HEARTWOOD. STOP THE SKELETONS BEFORE THEY REACH THE FINISH.");
            Tile(card, 0, 3, spawnSprite, Color.white, "", "ENEMIES WALK IN FROM HERE", Cream);
            Tile(card, 1, 3, leakSprite, Color.white, "", "DON'T LET THEM REACH THE FINISH", Cream);
            Tile(card, 2, 3, look.coinSprite, Gold, "", "EARN GOLD FOR EVERY KILL", Cream);
        }
        else if (index == 1)
        {
            Heading(card, "TOWER CONSTRUCTION", "TAP AN EMPTY PLOT, THEN PICK A TOWER. A TOWER STAYS FOR THE WHOLE LEVEL, SO CHOOSE WELL.");
            BuildManager build = BuildManager.instance != null ? BuildManager.instance : FindAnyObjectByType<BuildManager>();
            BuildMenuUI menu = FindAnyObjectByType<BuildMenuUI>(FindObjectsInactive.Include);
            int count = build != null && build.towerPrefabs != null ? build.towerPrefabs.Length : 0;
            for (int i = 0; i < count; i++)
            {
                Tower t = build.towerPrefabs[i];
                if (t == null) continue;
                Sprite icon = menu != null && i < menu.icons.Length && menu.icons[i] != null ? menu.icons[i].sprite : null;
                Tile(card, i, count, icon, Color.white, t.goldCost.ToString(), t.displayName.ToUpper() + "\n" + TowerLine(t), Cream);
            }
        }
        else
        {
            Heading(card, "WAVES", "SKELETONS COME IN WAVES. THE LAST WAVE OF EACH LEVEL BRINGS THE BOSS.");
            Tile(card, 0, 3, spawnSprite, Color.white, "", "TAP THE SKULL TO CALL THE NEXT WAVE EARLY", Cream);
            Tile(card, 1, 3, look.heartSprite, Color.white, "", "EVERY ENEMY THAT GETS THROUGH COSTS HEALTH", Cream);
            Tile(card, 2, 3, look.skullSprite, Color.white, "", "LOSE ALL HEALTH AND THE LEVEL IS LOST", Blood);
        }

        TMP_Text pageText = Label("Page", card, (index + 1) + " / " + PageCount, 30, Ink, new Vector2(0f, -285f), new Vector2(200f, 40f));
        pageText.color = new Color(Ink.r, Ink.g, Ink.b, 0.7f);

        Button("SkipButton", dim.transform, look.buttonAltSprite, "Skip", new Vector2(-200f, -385f), Skip);
        Button("NextButton", dim.transform, look.buttonSprite, index >= PageCount - 1 ? "Play!" : "Next", new Vector2(200f, -385f), Next);

        return card;
    }

    RectTransform BuildNamePage()
    {
        GameObject dim = NewUI("Instructions", transform);
        Stretch(dim.GetComponent<RectTransform>());
        Image dimImage = dim.AddComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, 0.6f);
        dim.transform.SetAsLastSibling();
        shown = dim;

        RectTransform card = Panel("Card", dim.transform, look.cardSprite, Color.white, new Vector2(0f, 20f), new Vector2(900f, 470f));

        RectTransform banner = Panel("Banner", dim.transform, look.insetSprite, Color.white, new Vector2(0f, 255f), new Vector2(480f, 100f));
        TMP_Text bannerText = Label("Title", banner, "WELCOME!", 58, Gold, new Vector2(0f, 2f), new Vector2(460f, 90f));
        AddRim(bannerText.gameObject, 3f);

        Label("PageTitle", card, "ENTER YOUR NAME", 56, Ink, new Vector2(0f, 120f), new Vector2(860f, 70f));
        Label("PageLine", card, "IT GOES ON THE ONLINE LEADERBOARD", 30, Ink, new Vector2(0f, 60f), new Vector2(860f, 50f));

        // The text box:
        RectTransform box = Panel("NameBox", card, look.insetSprite, Color.white, new Vector2(0f, -55f), new Vector2(620f, 110f));
        TMP_Text typed = Label("Text", box, "", 48, Cream, Vector2.zero, new Vector2(580f, 90f));
        typed.richText = false;
        typed.textWrappingMode = TextWrappingModes.NoWrap;
        AddRim(typed.gameObject, 2.5f);
        TMP_Text hint = Label("Placeholder", box, "TAP TO TYPE", 44, new Color(Cream.r, Cream.g, Cream.b, 0.45f), Vector2.zero, new Vector2(580f, 90f));

        // TMP_InputField needs a clipping viewport around the typed text and the placeholder.
        GameObject viewport = new GameObject("Viewport", typeof(RectTransform));
        RectTransform vp = (RectTransform)viewport.transform;
        vp.SetParent(box, false);
        vp.anchorMin = Vector2.zero;
        vp.anchorMax = Vector2.one;
        vp.offsetMin = new Vector2(16f, 8f);
        vp.offsetMax = new Vector2(-16f, -8f);
        viewport.AddComponent<RectMask2D>();
        typed.transform.SetParent(vp, false);
        hint.transform.SetParent(vp, false);
        typed.rectTransform.anchoredPosition = Vector2.zero;
        hint.rectTransform.anchoredPosition = Vector2.zero;

        nameField = box.gameObject.AddComponent<TMP_InputField>();
        nameField.textViewport = vp;
        nameField.textComponent = typed;
        nameField.placeholder = hint;
        nameField.characterLimit = OnlineScores.MaxNameLength;
        nameField.lineType = TMP_InputField.LineType.SingleLine;
        nameField.caretColor = Cream;
        nameField.customCaretColor = true;
        nameField.caretWidth = 3;
        // Letters, digits and spaces only, shown in capitals like the rest of the game's text.
        nameField.onValidateInput = (string text, int at, char c) =>
        {
            if (c < 128 && char.IsLetterOrDigit(c)) return char.ToUpperInvariant(c);
            if (c == ' ' && text.Length > 0) return ' ';
            return '\0';
        };

        TMP_Text limit = Label("Limit", card, "UP TO " + OnlineScores.MaxNameLength + " LETTERS AND NUMBERS", 26, Ink, new Vector2(0f, -150f), new Vector2(860f, 40f));
        limit.color = new Color(Ink.r, Ink.g, Ink.b, 0.7f);

        Button("SkipButton", dim.transform, look.buttonAltSprite, "Skip", new Vector2(-200f, -300f), Skip);
        Button("NextButton", dim.transform, look.buttonSprite, "OK", new Vector2(200f, -300f), Next);

        return card;
    }

    // What each tower is good at, in a few words.
    static string TowerLine(Tower t)
    {
        if (t.piercesArmour) return "MAGIC IGNORES ARMOUR";
        if (t.splashRadius > 0f) return "SPLASH HITS GROUPS";
        return "FAST SHOTS, LONG RANGE";
    }

    void Heading(Transform card, string title, string line)
    {
        Label("PageTitle", card, title, 60, Ink, new Vector2(0f, 230f), new Vector2(1160f, 70f));
        TMP_Text sub = Label("PageLine", card, line, 30, Ink, new Vector2(0f, 165f), new Vector2(1100f, 70f));
        sub.textWrappingMode = TextWrappingModes.Normal;
    }

    // One picture with a caption, on a dark inset.
    void Tile(Transform card, int slot, int count, Sprite icon, Color iconColour, string cost, string caption, Color captionColour)
    {
        float width = 340f;
        float gap = 40f;
        float x = (slot - (count - 1) * 0.5f) * (width + gap);

        RectTransform tile = Panel("Tile" + slot, card, look.insetSprite, Color.white, new Vector2(x, -55f), new Vector2(width, 330f));

        GameObject iconGo = NewUI("Icon", tile);
        Image iconImage = iconGo.AddComponent<Image>();
        iconImage.sprite = icon;
        iconImage.color = iconColour;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        Centered(iconGo, new Vector2(0f, 60f), new Vector2(150f, 150f));

        if (!string.IsNullOrEmpty(cost))
        {
            // The price, on the same coin the end card uses.
            GameObject coin = NewUI("Coin", tile);
            Image coinImage = coin.AddComponent<Image>();
            coinImage.sprite = look.coinSprite;
            coinImage.color = Gold;
            coinImage.preserveAspect = true;
            coinImage.raycastTarget = false;
            Centered(coin, new Vector2(-38f, -32f), new Vector2(36f, 36f));
            TMP_Text price = Label("Cost", tile, cost, 38, Gold, new Vector2(18f, -32f), new Vector2(100f, 44f));
            AddRim(price.gameObject, 2.5f);
        }

        TMP_Text text = Label("Caption", tile, caption, 33, captionColour, new Vector2(0f, string.IsNullOrEmpty(cost) ? -92f : -110f), new Vector2(width - 36f, 110f));
        text.textWrappingMode = TextWrappingModes.Normal;
        text.lineSpacing = 5f;
        AddRim(text.gameObject, 2.5f);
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
