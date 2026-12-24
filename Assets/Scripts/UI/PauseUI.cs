using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.UI;

// PauseUI: Pause button and pause card (resume, restart, how to play, sound, main menu).
public class PauseUI : MonoBehaviour
{
    public static PauseUI instance;

    [Header("Wiring")]
    // Round button background, the same one the build ring uses.
    public Sprite roundSprite;

    // The pause button sits just under this, right-aligned with it.
    public RectTransform placeBelow;

    [Header("Look")]
    public float buttonSize = 96f;
    public float gapBelow = 14f;

    public const string SoundKey = "SoundOn";

    static readonly Color Ink = new Color(0.27f, 0.16f, 0.09f);
    static readonly Color Gold = new Color(1f, 0.78f, 0.25f);

    private LevelEndUI look;
    private RectTransform pauseButton;
    private GameObject shown;
    private TMP_Text soundLabel;

    public bool IsOpen()
    {
        return shown != null;
    }

    public static bool SoundOn()
    {
        return PlayerPrefs.GetInt(SoundKey, 1) == 1;
    }

    void Awake()
    {
        instance = this;
        AudioListener.volume = SoundOn() ? 1f : 0f;
    }

    void Start()
    {
        look = GetComponent<LevelEndUI>();
        if (look == null)
        {
            Debug.LogWarning("PauseUI: needs a LevelEndUI on the same HUD.");
            enabled = false;
            return;
        }
        BuildPauseButton();
    }

    bool OtherCardUp()
    {
        return (InstructionsUI.instance != null && InstructionsUI.instance.IsOpen())
            || (GameManager.instance != null && GameManager.instance.isOver);
    }

    void Update()
    {
        if (pauseButton == null)
        {
            return;
        }

        bool showButton = !IsOpen() && !OtherCardUp();
        pauseButton.gameObject.SetActive(showButton);
        if (showButton)
        {
            PlaceButton();
        }

        // Android Back arrives as Escape.
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (LeaderboardUI.instance != null && LeaderboardUI.instance.IsOpen()) LeaderboardUI.instance.Close();
            else if (IsOpen()) Resume();
            else Pause();
        }
    }

    // Under the health bar, right edges lined up.
    void PlaceButton()
    {
        RectTransform parent = (RectTransform)pauseButton.parent;
        if (placeBelow == null)
        {
            pauseButton.anchoredPosition = new Vector2(parent.rect.xMax - 30f - buttonSize * 0.5f, parent.rect.yMax - 150f);
            return;
        }

        Vector3[] corners = new Vector3[4];
        placeBelow.GetWorldCorners(corners); // 0 bottom-left, 3 bottom-right
        Vector3 bottomRight = parent.InverseTransformPoint(corners[3]);
        pauseButton.anchoredPosition = new Vector2(bottomRight.x - buttonSize * 0.5f, bottomRight.y - gapBelow - buttonSize * 0.5f);
    }

    void BuildPauseButton()
    {
        GameObject go = NewUI("PauseButton", transform);
        pauseButton = Centered(go, Vector2.zero, new Vector2(buttonSize, buttonSize));
        Image bg = go.AddComponent<Image>();
        bg.sprite = roundSprite;
        bg.preserveAspect = true;

        Button button = go.AddComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener(Pause);
        ColorBlock colours = button.colors;
        colours.pressedColor = new Color(0.8f, 0.75f, 0.68f);
        colours.fadeDuration = 0.05f;
        button.colors = colours;

        // Two ink bars, sized to the button.
        float barW = buttonSize * 0.13f;
        float barH = buttonSize * 0.40f;
        float apart = buttonSize * 0.12f;
        for (int i = 0; i < 2; i++)
        {
            GameObject bar = NewUI("Bar" + i, go.transform);
            Image barImage = bar.AddComponent<Image>();
            barImage.color = Ink;
            barImage.raycastTarget = false;
            Centered(bar, new Vector2(i == 0 ? -apart : apart, 0f), new Vector2(barW, barH));
        }

        PlaceButton();
    }

    public void Pause()
    {
        if (IsOpen() || OtherCardUp())
        {
            return;
        }

        GameAudio.PlayClick();

        if (BuildManager.instance != null)
        {
            BuildManager.instance.Close();
        }

        Time.timeScale = 0f;
        BuildCard();
    }

    public void Resume()
    {
        GameAudio.PlayClick();
        CloseCard();
        Time.timeScale = 1f;
    }

    public void Restart()
    {
        GameAudio.PlayClick();
        CloseCard();
        look.Retry(); // puts timeScale back to 1 and reloads this level
    }

    public void MainMenu()
    {
        GameAudio.PlayClick();
        CloseCard();
        look.Menu(); // puts timeScale back to 1 and loads the main menu
    }

    // Opens the how-to-play pages.
    public void HowToPlay()
    {
        GameAudio.PlayClick();
        if (InstructionsUI.instance == null)
        {
            return;
        }
        CloseCard();
        InstructionsUI.instance.Open();
    }

    public void ToggleSound()
    {
        bool on = !SoundOn();
        PlayerPrefs.SetInt(SoundKey, on ? 1 : 0);
        PlayerPrefs.Save();
        AudioListener.volume = on ? 1f : 0f;
        if (soundLabel != null)
        {
            soundLabel.text = SoundText();
        }
        GameAudio.PlayClick(); // heard only when sound has just been turned on
    }

    static string SoundText()
    {
        return SoundOn() ? "SOUND: ON" : "SOUND: OFF";
    }

    void CloseCard()
    {
        if (shown != null)
        {
            Destroy(shown);
            shown = null;
        }
        soundLabel = null;
    }

    // Builds the card and returns it.
    public RectTransform BuildCard()
    {
        if (look == null) look = GetComponent<LevelEndUI>();
        if (shown != null) DestroyImmediate(shown);

        GameObject dim = NewUI("Paused", transform);
        Stretch(dim.GetComponent<RectTransform>());
        Image dimImage = dim.AddComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, 0.6f);
        dim.transform.SetAsLastSibling();
        shown = dim;

        RectTransform card = Panel("Card", dim.transform, look.cardSprite, Color.white, new Vector2(0f, -20f), new Vector2(560f, 790f));

        RectTransform banner = Panel("Banner", dim.transform, look.insetSprite, Color.white, new Vector2(0f, 375f), new Vector2(440f, 100f));
        TMP_Text bannerText = Label("Title", banner, "PAUSED", 58, Gold, new Vector2(0f, 2f), new Vector2(420f, 90f));
        AddRim(bannerText.gameObject, 3f);

        bool canShowHelp = InstructionsUI.instance != null;
        float top = 262f;
        float step = 110f;
        float y = top;

        MakeButton("ResumeButton", card, look.buttonSprite, "Resume", new Vector2(0f, y), Resume);
        y -= step;
        MakeButton("RestartButton", card, look.buttonAltSprite, "Restart Level", new Vector2(0f, y), Restart);
        y -= step;
        if (canShowHelp)
        {
            MakeButton("HelpButton", card, look.buttonAltSprite, "How to Play", new Vector2(0f, y), HowToPlay);
            y -= step;
        }
        MakeButton("LeaderboardButton", card, look.buttonAltSprite, "Leaderboard", new Vector2(0f, y), look.OpenLeaderboard);
        y -= step;
        soundLabel = MakeButton("SoundButton", card, look.buttonAltSprite, SoundText(), new Vector2(0f, y), ToggleSound);
        y -= step;
        MakeButton("MainMenuButton", card, look.buttonAltSprite, "Main Menu", new Vector2(0f, y), MainMenu);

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

    TMP_Text MakeButton(string name, Transform parent, Sprite sprite, string text, Vector2 pos, UnityEngine.Events.UnityAction action)
    {
        RectTransform r = Panel(name, parent, sprite, Color.white, pos, new Vector2(420f, 104f));
        Button button = r.gameObject.AddComponent<Button>();
        button.targetGraphic = r.GetComponent<Image>();
        button.onClick.AddListener(action);

        ColorBlock colours = button.colors;
        colours.pressedColor = new Color(0.8f, 0.75f, 0.68f);
        colours.fadeDuration = 0.05f;
        button.colors = colours;

        TMP_Text label = Label("Text", r, text.ToUpper(), 42, Ink, new Vector2(0f, 2f), new Vector2(400f, 90f));
        UIText.Drop(label.gameObject, new Color(1f, 1f, 1f, 0.5f), new Vector2(0f, -2f));
        return label;
    }
}
