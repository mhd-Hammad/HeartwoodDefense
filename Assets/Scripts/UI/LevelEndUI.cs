using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

// LevelEndUI: Victory and defeat cards, score, and moving between levels.
public class LevelEndUI : MonoBehaviour
{
    public static LevelEndUI instance;

    [Header("Where the buttons go")]
    // The scene that "Next Level" loads.
    public string nextLevel = "";

    // The main menu, and the level "Play again" starts from.
    public string menuScene = "MainMenu";
    public string firstLevel = "Level01";

    [Header("Art")]
    public Font font;
    // The same font as a TextMeshPro asset, used by every label the cards build.
    public TMP_FontAsset tmpFont;
    public Sprite cardSprite;      // light panel, the card itself
    public Sprite insetSprite;     // dark panel behind the numbers
    public Sprite buttonSprite;    // main button
    public Sprite buttonAltSprite; // second button
    public Sprite coinSprite;
    public Sprite heartSprite;
    public Sprite skullSprite;
    public Sprite logoSprite;      // Heartwood Defense title, for the Game Complete page
    public Sprite starSprite;

    [Header("Timing")]
    // A short pause so the last enemy can be seen falling before the card covers the board.
    public float delay = 0.6f;

    // Colours taken from the Kenney panels so the text sits on them comfortably.
    static readonly Color Ink = new Color(0.27f, 0.16f, 0.09f);
    static readonly Color Cream = new Color(1f, 0.96f, 0.86f);
    static readonly Color Gold = new Color(1f, 0.78f, 0.25f);
    static readonly Color Leaf = new Color(0.45f, 0.80f, 0.30f);
    static readonly Color Blood = new Color(0.86f, 0.27f, 0.22f);

    private GameObject shown;

    // Totals for the whole run, added to each time a level is won and cleared.
    public static int runLevels = 0;
    public static int runWaves = 0;
    public static int runKills = 0;
    public static int runGold = 0;

    void Awake()
    {
        instance = this;

        // The leaderboard card lives on the same HUD and borrows this card's look.
        if (GetComponent<LeaderboardUI>() == null)
        {
            gameObject.AddComponent<LeaderboardUI>();
        }
    }

    public void OpenLeaderboard()
    {
        LeaderboardUI board = GetComponent<LeaderboardUI>();
        if (board != null) board.Open();
    }

    public void ShowVictory()
    {
        bool last = string.IsNullOrEmpty(nextLevel);

        // Winning a level opens the next one on the main menu.
        if (!last)
        {
            PlayerPrefs.SetInt(MainMenuUI.UnlockPrefix + nextLevel, 1);
            PlayerPrefs.Save();
        }

        GameManager game = GameManager.instance;
        WaveManager waves = WaveManager.instance;
        runLevels = runLevels + 1;
        runWaves = runWaves + (waves != null ? waves.TotalWaves() : 0);
        runKills = runKills + (game != null ? game.enemiesDefeated : 0);
        runGold = runGold + (game != null ? game.goldEarned : 0);

        StartCoroutine(ShowAfterDelay(last ? Kind.Complete : Kind.Victory));
    }

    public void ShowDefeat()
    {
        StartCoroutine(ShowAfterDelay(Kind.Defeat));
    }

    public enum Kind { Victory, Defeat, Complete }

    IEnumerator ShowAfterDelay(Kind kind)
    {
        yield return new WaitForSecondsRealtime(delay);

        RectTransform card = Build(kind);

        // Pop in:
        float t = 0f;
        while (t < 1f)
        {
            t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 0.25f);
            float s = 1f + 0.08f * Mathf.Sin(t * Mathf.PI) - 0.15f * (1f - t) * (1f - t);
            card.localScale = new Vector3(s, s, 1f);
            yield return null;
        }

        card.localScale = Vector3.one;
    }

    // Builds the overlay and card and returns the card.
    public RectTransform Build(Kind kind)
    {
        if (shown != null)
        {
            DestroyImmediate(shown);
        }

        GameManager game = GameManager.instance != null ? GameManager.instance : FindAnyObjectByType<GameManager>();
        WaveManager waves = WaveManager.instance != null ? WaveManager.instance : FindAnyObjectByType<WaveManager>();

        // Full-screen dim.
        GameObject dim = NewUI("LevelEnd", transform);
        Stretch(dim.GetComponent<RectTransform>());
        Image dimImage = dim.AddComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, 0.55f);
        dim.transform.SetAsLastSibling();
        shown = dim;

        if (kind == Kind.Complete)
        {
            dimImage.color = new Color(0f, 0f, 0f, 0.7f);
            return BuildCompletePage(dim.transform);
        }

        RectTransform card = Panel("Card", dim.transform, cardSprite, Color.white, new Vector2(0f, 0f), new Vector2(940f, 700f));

        string title;
        string subtitle;
        Color titleColour;

        if (kind == Kind.Victory)
        {
            title = "Victory!";
            subtitle = "The forest holds";
            titleColour = Leaf;
        }
        else if (kind == Kind.Complete)
        {
            title = "All levels cleared";
            subtitle = "The heartwood is safe";
            titleColour = Gold;
        }
        else
        {
            title = "Defeat";
            subtitle = "The heartwood has fallen";
            titleColour = Blood;
        }

        Label("Title", card, title.ToUpper(), kind == Kind.Complete ? 84 : 110, titleColour, new Vector2(0f, 255f), new Vector2(880f, 130f), true);
        Label("Subtitle", card, subtitle.ToUpper(), 40, Ink, new Vector2(0f, 165f), new Vector2(880f, 56f), false);

        // The numbers, on a darker inset.
        RectTransform inset = Panel("Stats", card, insetSprite, Color.white, new Vector2(0f, -15f), new Vector2(800f, 250f));

        int earned = game != null ? game.goldEarned : 0;
        int health = game != null ? game.baseHealth : 0;
        int fullHealth = game != null ? game.startingHealth : 0;
        int waveCount = waves != null ? waves.TotalWaves() : 0;
        int reached = waves != null ? Mathf.Min(waves.currentWave, waveCount) : 0;

        Stat(inset, coinSprite, Gold, "Gold earned", earned.ToString(), new Vector2(0f, 80f));

        if (kind == Kind.Defeat)
        {
            Stat(inset, skullSprite, Color.white, "Reached wave", reached + " / " + waveCount, new Vector2(0f, 0f));
        }
        else
        {
            Stat(inset, heartSprite, Color.white, "Heartwood", health + " / " + fullHealth, new Vector2(0f, 0f));
        }

        // This level's score (health x 20 + kills x 10 + seconds saved x 5), worked out by GameManager just before the card was built.
        Stat(inset, starSprite, Color.white, "Score", OnlineScores.lastScore.ToString(), new Vector2(0f, -80f));
        if (OnlineScores.lastWasBest && OnlineScores.lastScore > 0)
        {
            NewBestStamp(card, new Vector2(372f, 300f));
        }

        // Buttons.
        string firstText;
        UnityEngine.Events.UnityAction firstAction;

        if (kind == Kind.Victory)
        {
            firstText = "Next level";
            firstAction = NextLevel;
        }
        else if (kind == Kind.Complete)
        {
            firstText = "Play again";
            firstAction = PlayFromStart;
        }
        else
        {
            firstText = "Retry";
            firstAction = Retry;
        }

        Button("NextButton", card, buttonSprite, firstText, new Vector2(-300f, -265f), firstAction, 280f, 42);
        Button("LeaderboardButton", card, buttonAltSprite, "Leaderboard", new Vector2(0f, -265f), OpenLeaderboard, 280f, 34);
        Button("MenuButton", card, buttonAltSprite, "Menu", new Vector2(300f, -265f), Menu, 280f, 42);

        return card;
    }

    // The last screen of the game:
    RectTransform BuildCompletePage(Transform parent)
    {
        RectTransform page = Panel("CompletePage", parent, cardSprite, Color.white, Vector2.zero, new Vector2(1280f, 880f));

        GameObject logo = NewUI("Logo", page);
        Image logoImage = logo.AddComponent<Image>();
        logoImage.sprite = logoSprite;
        logoImage.preserveAspect = true;
        logoImage.raycastTarget = false;
        Centered(logo, new Vector2(0f, 305f), new Vector2(560f, 205f));

        for (int side = -1; side <= 1; side += 2)
        {
            GameObject star = NewUI("Star", page);
            Image starImage = star.AddComponent<Image>();
            starImage.sprite = starSprite;
            starImage.preserveAspect = true;
            starImage.raycastTarget = false;
            Centered(star, new Vector2(side * 380f, 305f), new Vector2(80f, 80f));
            star.transform.localRotation = Quaternion.Euler(0f, 0f, side * -12f);
        }

        Label("Headline", page, "YOU COMPLETED THE GAME!", 74, Gold, new Vector2(0f, 135f), new Vector2(1200f, 100f), true);
        Label("Subtitle", page, "THE HEARTWOOD IS SAFE. THE FOREST THANKS YOU.", 34, Ink, new Vector2(0f, 50f), new Vector2(1200f, 50f), false);

        RectTransform strip = Panel("Totals", page, insetSprite, Color.white, new Vector2(0f, -115f), new Vector2(1120f, 190f));
        string[] names = { "Levels", "Waves", "Enemies defeated", "Gold earned" };
        int[] values = { runLevels, runWaves, runKills, runGold };
        for (int i = 0; i < names.Length; i++)
        {
            float x = -420f + i * 280f;
            TMP_Text number = Label("Value", strip, values[i].ToString(), 64, Gold, new Vector2(x, 28f), new Vector2(270f, 80f), false);
            AddRim(number.gameObject, 3.5f);
            TMP_Text caption = Label("Name", strip, names[i].ToUpper(), 26, Cream, new Vector2(x, -46f), new Vector2(270f, 40f), false);
            AddRim(caption.gameObject, 2f);
        }

        TMP_Text best = Label("BestTotal", page, "YOUR BEST TOTAL SCORE: " + OnlineScores.TotalBest(), 38, Ink, new Vector2(0f, -248f), new Vector2(1200f, 50f), false);
        best.raycastTarget = false;

        Button("PlayAgainButton", page, buttonSprite, "Play again", new Vector2(-400f, -335f), PlayFromStart);
        Button("LeaderboardButton", page, buttonAltSprite, "Leaderboard", new Vector2(0f, -335f), OpenLeaderboard, 330f, 38);
        Button("MenuButton", page, buttonAltSprite, "Menu", new Vector2(400f, -335f), Menu);

        return page;
    }

    // ---- Button actions -------------------------------------------------------------------

    public void NextLevel()
    {
        Load(nextLevel);
    }

    public void Retry()
    {
        Load(SceneManager.GetActiveScene().name);
    }

    public void PlayFromStart()
    {
        Load(firstLevel);
    }

    public void Menu()
    {
        Load(menuScene);
    }

    void Load(string scene)
    {
        if (string.IsNullOrEmpty(scene))
        {
            return;
        }

        // Going back to the menu or the first level begins a new run.
        if (scene == menuScene || scene == firstLevel)
        {
            ResetRun();
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }

    public static void ResetRun()
    {
        runLevels = 0;
        runWaves = 0;
        runKills = 0;
        runGold = 0;
    }

    // ---- Small builders ------------------------------------------------------------------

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

    TMP_Text Label(string name, Transform parent, string text, int size, Color colour, Vector2 pos, Vector2 box, bool chunky)
    {
        GameObject go = NewUI(name, parent);
        Centered(go, pos, box);
        TMP_Text label = UIText.Add(go, tmpFont, text, size, colour);

        if (chunky)
        {
            // A dark rim and a drop below it give the chunky cartoon title of the reference cards.
            UIText.Rim(go, Ink, 4f);
            UIText.Drop(go, new Color(0f, 0f, 0f, 0.35f), new Vector2(0f, -9f));
        }

        return label;
    }

    void Stat(Transform parent, Sprite icon, Color iconColour, string name, string value, Vector2 pos)
    {
        GameObject row = NewUI(name, parent);
        Centered(row, pos, new Vector2(700f, 64f));

        GameObject iconGo = NewUI("Icon", row.transform);
        Image iconImage = iconGo.AddComponent<Image>();
        iconImage.sprite = icon;
        iconImage.color = iconColour;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        Centered(iconGo, new Vector2(-300f, 0f), new Vector2(52f, 52f));

        TMP_Text left = Label("Name", row.transform, name.ToUpper(), 40, Cream, new Vector2(-40f, 0f), new Vector2(420f, 64f), false);
        left.alignment = TextAlignmentOptions.Left;
        AddRim(left.gameObject, 2.5f);

        TMP_Text right = Label("Value", row.transform, value, 46, Gold, new Vector2(200f, 0f), new Vector2(300f, 64f), false);
        right.alignment = TextAlignmentOptions.Right;
        AddRim(right.gameObject, 3f);
    }

    static void AddRim(GameObject go, float size)
    {
        UIText.Rim(go, Ink, size);
    }

    // A gold "NEW BEST!" sticker, tilted, on the corner of the card.
    void NewBestStamp(Transform card, Vector2 pos)
    {
        RectTransform tag = Panel("NewBest", card, insetSprite, Color.white, pos, new Vector2(250f, 76f));
        tag.localRotation = Quaternion.Euler(0f, 0f, -10f);
        TMP_Text text = Label("Text", tag, "NEW BEST!", 40, Gold, new Vector2(0f, 2f), new Vector2(240f, 70f), false);
        AddRim(text.gameObject, 3f);
    }

    void Button(string name, Transform parent, Sprite sprite, string text, Vector2 pos, UnityEngine.Events.UnityAction action, float width = 330f, int fontSize = 44)
    {
        RectTransform r = Panel(name, parent, sprite, Color.white, pos, new Vector2(width, 104f));
        Button button = r.gameObject.AddComponent<Button>();
        button.targetGraphic = r.GetComponent<Image>();
        button.onClick.AddListener(action);

        ColorBlock colours = button.colors;
        colours.pressedColor = new Color(0.8f, 0.75f, 0.68f);
        colours.fadeDuration = 0.05f;
        button.colors = colours;

        TMP_Text label = Label("Text", r, text.ToUpper(), fontSize, Ink, new Vector2(0f, 2f), new Vector2(width - 20f, 90f), false);
        UIText.Drop(label.gameObject, new Color(1f, 1f, 1f, 0.5f), new Vector2(0f, -2f));
    }
}
