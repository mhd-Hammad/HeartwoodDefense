using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

// MainMenuUI: The main menu: level buttons, leaderboard, sound and quit.
public class MainMenuUI : MonoBehaviour
{
    [Header("Wiring")]
    public Sprite background;   // a render of Level 1
    public Sprite lockSprite;   // optional padlock for the locked level

    [Header("Levels")]
    public string level1 = "Level01";
    public string level2 = "Level02";

    // Off makes Level 2 playable straight away, for a demo.
    public bool lockLevel2 = true;

    public const string UnlockPrefix = "Unlocked_";

    static readonly Color Ink = new Color(0.27f, 0.16f, 0.09f);
    static readonly Color Cream = new Color(1f, 0.96f, 0.86f);
    static readonly Color Gold = new Color(1f, 0.78f, 0.25f);

    private LevelEndUI look;
    private GameObject shown;
    private TMP_Text soundLabel;

    public static bool Unlocked(string level)
    {
        return PlayerPrefs.GetInt(UnlockPrefix + level, 0) == 1;
    }

    void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.volume = PauseUI.SoundOn() ? 1f : 0f;
    }

    void Start()
    {
        Build();
        OnlineScores.Get(); // sign in early so the leaderboard opens quickly
    }

    void Update()
    {
        bool boardOpen = LeaderboardUI.instance != null && LeaderboardUI.instance.IsOpen();
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (boardOpen) LeaderboardUI.instance.Close();
            else Quit();
        }
    }

    // Builds the page.
    public RectTransform Build()
    {
        look = GetComponent<LevelEndUI>();
        if (shown != null) DestroyImmediate(shown);

        GameObject page = NewUI("MainMenu", transform);
        RectTransform pageRect = page.GetComponent<RectTransform>();
        Stretch(pageRect);
        page.transform.SetAsFirstSibling();
        shown = page;

        // The picture fills the screen whatever its shape, cropping rather than stretching.
        GameObject bg = NewUI("Background", page.transform);
        Image bgImage = bg.AddComponent<Image>();
        bgImage.sprite = background;
        bgImage.raycastTarget = false;
        Centered(bg, Vector2.zero, new Vector2(100f, 100f));
        AspectRatioFitter fit = bg.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = background != null ? background.rect.width / background.rect.height : 16f / 9f;

        GameObject dim = NewUI("Dim", page.transform);
        Stretch(dim.GetComponent<RectTransform>());
        Image dimImage = dim.AddComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, 0.35f);
        dimImage.raycastTarget = false;

        GameObject logo = NewUI("Logo", page.transform);
        Image logoImage = logo.AddComponent<Image>();
        logoImage.sprite = look.logoSprite;
        logoImage.preserveAspect = true;
        logoImage.raycastTarget = false;
        Centered(logo, new Vector2(0f, 345f), new Vector2(660f, 250f));

        RectTransform card = Panel("Card", page.transform, look.cardSprite, Color.white, new Vector2(0f, -115f), new Vector2(560f, 640f));

        float y = 225f;
        const float step = 112f;

        MakeButton("Level1Button", card, look.buttonSprite, "Level 1", new Vector2(0f, y), () => Play(level1), true);
        y -= step;

        bool open2 = !lockLevel2 || Unlocked(level2);
        TMP_Text level2Text = MakeButton("Level2Button", card, open2 ? look.buttonSprite : look.buttonAltSprite,
            "Level 2", new Vector2(0f, y), () => Play(level2), open2);
        if (!open2)
        {
            level2Text.text = "LEVEL 2\n<size=24>WIN LEVEL 1 TO UNLOCK</size>";
            level2Text.lineSpacing = -15f;
        }
        y -= step;

        MakeButton("LeaderboardButton", card, look.buttonAltSprite, "Leaderboard", new Vector2(0f, y), look.OpenLeaderboard, true);
        y -= step;
        soundLabel = MakeButton("SoundButton", card, look.buttonAltSprite, SoundText(), new Vector2(0f, y), ToggleSound, true);
        y -= step;
        MakeButton("QuitButton", card, look.buttonAltSprite, "Quit", new Vector2(0f, y), Quit, true);

        string who = OnlineScores.HasName() ? "PLAYING AS " + OnlineScores.PlayerName() : "";
        if (OnlineScores.TotalBest() > 0) who = who + "   -   BEST TOTAL " + OnlineScores.TotalBest();
        TMP_Text footer = Label("PlayingAs", page.transform, who, 30, Cream, new Vector2(0f, -490f), new Vector2(1400f, 44f));
        AddRim(footer.gameObject, 2.5f);

        return pageRect;
    }

    void Play(string level)
    {
        GameAudio.PlayClick();
        Time.timeScale = 1f;
        LevelEndUI.ResetRun();
        SceneManager.LoadScene(level);
    }

    void ToggleSound()
    {
        bool on = !PauseUI.SoundOn();
        PlayerPrefs.SetInt(PauseUI.SoundKey, on ? 1 : 0);
        PlayerPrefs.Save();
        AudioListener.volume = on ? 1f : 0f;
        if (soundLabel != null) soundLabel.text = SoundText().ToUpper();
        GameAudio.PlayClick();
    }

    static string SoundText()
    {
        return PauseUI.SoundOn() ? "SOUND: ON" : "SOUND: OFF";
    }

    void Quit()
    {
        GameAudio.PlayClick();
        Application.Quit();
    }

    // ---- Small builders, the same as the other cards' ----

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

    TMP_Text MakeButton(string name, Transform parent, Sprite sprite, string text, Vector2 pos, UnityEngine.Events.UnityAction action, bool enabled)
    {
        RectTransform r = Panel(name, parent, sprite, Color.white, pos, new Vector2(420f, 96f));
        Button button = r.gameObject.AddComponent<Button>();
        button.targetGraphic = r.GetComponent<Image>();
        button.onClick.AddListener(action);
        button.interactable = enabled;

        ColorBlock colours = button.colors;
        colours.pressedColor = new Color(0.8f, 0.75f, 0.68f);
        colours.disabledColor = new Color(0.82f, 0.8f, 0.76f, 1f);
        colours.fadeDuration = 0.05f;
        button.colors = colours;

        TMP_Text label = Label("Text", r, text.ToUpper(), enabled ? 42 : 34, Ink, new Vector2(0f, 2f), new Vector2(400f, 86f));
        if (!enabled) label.color = new Color(Ink.r, Ink.g, Ink.b, 0.9f);
        UIText.Drop(label.gameObject, new Color(1f, 1f, 1f, 0.5f), new Vector2(0f, -2f));
        return label;
    }
}
