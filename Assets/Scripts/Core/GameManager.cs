using UnityEngine;

// GameManager: Holds the level state: gold, Heartwood health, kills, and win or loss.
public class GameManager : MonoBehaviour
{
    // The one copy of this in the scene, so anything can reach it.
    public static GameManager instance;

    [Header("Starting values")]
    public int startingGold = 220;

    // How much punishment the heartwood can take.
    public int startingHealth = 100;

    [Header("Current values - read these, do not set them by hand")]
    public int gold = 0;
    public int baseHealth = 0;

    // Everything earned this level, kills and rewards together.
    public int goldEarned = 0;

    // Enemies killed this level, for the end card.
    public int enemiesDefeated = 0;

    // True once the level has been won or lost, so a late enemy cannot change the result.
    public bool isOver = false;

    void Awake()
    {
        instance = this;

        // The Editor does not reliably put timeScale back after a session that ended.
        Time.timeScale = 1f;

        // Nobody touches the screen.
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        // Starts signing in to the leaderboard now, so it is ready by the end of the level.
        OnlineScores.Get();

        gold = startingGold;
        baseHealth = startingHealth;
        goldEarned = 0;
        enemiesDefeated = 0;
        isOver = false;
    }

    public void AddGold(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        gold = gold + amount;
        goldEarned = goldEarned + amount;

        // The coin chime rides on the income itself.
        GameAudio.PlayGold();
    }

    public bool CanAfford(int cost)
    {
        return gold >= cost;
    }

    // Spends the gold only if there is enough.
    public bool TrySpend(int cost)
    {
        if (cost > gold)
        {
            return false;
        }

        gold = gold - cost;
        return true;
    }

    // An enemy reached the finish gate.
    public void ApplyLeak(int damage)
    {
        if (isOver)
        {
            return;
        }

        if (damage < 0)
        {
            damage = 0;
        }

        // Mathf.Max stops the health going below zero.
        baseHealth = Mathf.Max(0, baseHealth - damage);

        if (baseHealth <= 0)
        {
            Defeat();
        }
    }

    public void Victory()
    {
        if (isOver)
        {
            return;
        }

        isOver = true;

        // Sounded BEFORE time stops.
        GameAudio.PlayVictory();

        Time.timeScale = 0f;
        ReportScore();

        // The card decides by itself whether this is "next level" or "game complete".
        if (LevelEndUI.instance != null)
        {
            LevelEndUI.instance.ShowVictory();
        }
    }

    public void Defeat()
    {
        if (isOver)
        {
            return;
        }

        isOver = true;
        GameAudio.PlayDefeat();
        Time.timeScale = 0f;
        ReportScore();

        if (LevelEndUI.instance != null)
        {
            LevelEndUI.instance.ShowDefeat();
        }
    }

    // Works out this level's score and hands it to OnlineScores, before the end card is built.
    void ReportScore()
    {
        float saved = WaveManager.instance != null ? WaveManager.instance.secondsSaved : 0f;
        OnlineScores.LevelFinished(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, baseHealth, enemiesDefeated, saved);
    }
}
