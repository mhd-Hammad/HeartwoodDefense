using System.Collections.Generic;
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;
using Firebase.Firestore;
using UnityEngine;

// OnlineScores: Firebase sign-in, player name and saving and loading leaderboard scores.
public class OnlineScores : MonoBehaviour
{
    public const int PointsPerHealth = 20;
    public const int PointsPerKill = 10;
    public const int PointsPerSecondSaved = 5;
    public const int MaxNameLength = 16;

    const string NameKey = "PlayerName";
    const string Collection = "scores";

    static OnlineScores instance;

    FirebaseAuth auth;
    FirebaseFirestore db;
    bool ready;
    bool pendingUpload;

    // Read by the end card and the Editor checks.
    public static int lastScore;
    public static bool lastWasBest;
    public static string status = "not started";

    public static OnlineScores Get()
    {
        if (instance == null)
        {
            GameObject go = new GameObject("OnlineScores");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<OnlineScores>();
            instance.Connect();
        }
        return instance;
    }

    // ---- Name ----

    public static bool HasName()
    {
        return !string.IsNullOrEmpty(PlayerPrefs.GetString(NameKey, ""));
    }

    public static string PlayerName()
    {
        return PlayerPrefs.GetString(NameKey, "");
    }

    // Letters, digits and single spaces only, at most MaxNameLength.
    public static string CleanName(string raw)
    {
        if (raw == null) return "";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (char c in raw.Trim())
        {
            if (sb.Length >= MaxNameLength) break;
            if (char.IsLetterOrDigit(c) && c < 128) sb.Append(char.ToUpperInvariant(c));
            else if (c == ' ' && sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(' ');
        }
        return sb.ToString().Trim();
    }

    public static string GuestName()
    {
        return "KNIGHT " + Random.Range(1000, 10000);
    }

    public static void SetName(string name)
    {
        string clean = CleanName(name);
        if (clean.Length == 0) clean = GuestName();
        PlayerPrefs.SetString(NameKey, clean);
        PlayerPrefs.Save();
        Get().pendingUpload = true;
        Get().TryUpload();
    }

    // ---- Scores ----

    public static int ScoreFor(int healthLeft, int kills, float secondsSaved)
    {
        return Mathf.Max(0, healthLeft) * PointsPerHealth
            + Mathf.Max(0, kills) * PointsPerKill
            + Mathf.RoundToInt(Mathf.Max(0f, secondsSaved) * PointsPerSecondSaved);
    }

    public static int BestFor(string level)
    {
        return PlayerPrefs.GetInt("Best_" + level, 0);
    }

    public static int TotalBest()
    {
        return BestFor("Level01") + BestFor("Level02");
    }

    // Called by GameManager when a level is won or lost.
    public static void LevelFinished(string level, int healthLeft, int kills, float secondsSaved)
    {
        lastScore = ScoreFor(healthLeft, kills, secondsSaved);
        lastWasBest = lastScore > BestFor(level);
        Debug.Log("OnlineScores: " + level + " scored " + lastScore + " (health " + healthLeft + ", kills " + kills + ", " + secondsSaved.ToString("0") + " s saved), best was " + BestFor(level));

        if (!lastWasBest)
        {
            return;
        }

        PlayerPrefs.SetInt("Best_" + level, lastScore);
        PlayerPrefs.Save();
        Get().pendingUpload = true;
        Get().TryUpload();
    }

    // ---- Firebase ----

    void Connect()
    {
        status = "connecting";

        // If Firebase's native library is missing on this platform, stay offline instead of breaking the game.
        try
        {
            StartFirebase();
        }
        catch (System.Exception e)
        {
            status = "Firebase not available on this device";
            Debug.LogWarning("OnlineScores: " + status + " (" + e.GetBaseException().Message + ")");
        }
    }

    void StartFirebase()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(check =>
        {
            if (check.Result != DependencyStatus.Available)
            {
                status = "Firebase not available: " + check.Result;
                Debug.LogWarning("OnlineScores: " + status);
                return;
            }

            FirebaseApp app;
#if UNITY_EDITOR
            // In the Editor, a named app built from the same config file, as Firebase advises.
            AppOptions options = AppOptions.LoadFromJsonConfig(System.IO.File.ReadAllText("Assets/google-services.json"));
            app = FirebaseApp.GetInstance("EditorGame") ?? FirebaseApp.Create(options, "EditorGame");
#else
            app = FirebaseApp.DefaultInstance;
#endif
            auth = FirebaseAuth.GetAuth(app);
            db = FirebaseFirestore.GetInstance(app);

            // The anonymous user is remembered on the phone, so the same player keeps one row.
            if (auth.CurrentUser != null)
            {
                SignedIn();
                return;
            }

            auth.SignInAnonymouslyAsync().ContinueWithOnMainThread(signIn =>
            {
                if (signIn.IsFaulted || signIn.IsCanceled)
                {
                    status = "sign-in failed";
                    Debug.LogWarning("OnlineScores: anonymous sign-in failed: " + (signIn.Exception != null ? signIn.Exception.GetBaseException().Message : "cancelled"));
                    return;
                }
                SignedIn();
            });
        });
    }

    void SignedIn()
    {
        ready = true;
        status = "signed in";
        Debug.Log("OnlineScores: signed in anonymously");
        TryUpload();
    }

    public static string UserId()
    {
        return instance != null && instance.auth != null && instance.auth.CurrentUser != null ? instance.auth.CurrentUser.UserId : "";
    }

    void TryUpload()
    {
        if (!pendingUpload || !ready || !HasName() || TotalBest() <= 0)
        {
            return;
        }

        pendingUpload = false;
        var row = new Dictionary<string, object>
        {
            { "name", PlayerName() },
            { "score", TotalBest() },
            { "level01", BestFor("Level01") },
            { "level02", BestFor("Level02") },
            { "updated", FieldValue.ServerTimestamp },
        };

        status = "uploading";
        db.Collection(Collection).Document(auth.CurrentUser.UserId).SetAsync(row).ContinueWithOnMainThread(write =>
        {
            if (write.IsFaulted || write.IsCanceled)
            {
                pendingUpload = true; // try again next time something changes
                status = "upload failed";
                Debug.LogWarning("OnlineScores: upload failed: " + (write.Exception != null ? write.Exception.GetBaseException().Message : "cancelled"));
                return;
            }
            status = "uploaded";
            Debug.Log("OnlineScores: uploaded " + PlayerName() + " with " + TotalBest());
        });
    }

    // ---- Reading the leaderboard ----

    public class Row
    {
        public int rank;
        public string name;
        public int score;
        public bool mine;
    }

    public static bool Ready()
    {
        return instance != null && instance.ready;
    }

    // The best `count` players, highest first.
    public static void FetchTop(int count, System.Action<List<Row>, string> done)
    {
        OnlineScores me = Get();
        if (!me.ready)
        {
            done(null, status);
            return;
        }

        string myId = UserId();
        me.db.Collection(Collection).OrderByDescending("score").Limit(count).GetSnapshotAsync().ContinueWithOnMainThread(read =>
        {
            if (read.IsFaulted || read.IsCanceled)
            {
                Debug.LogWarning("OnlineScores: reading the leaderboard failed: " + (read.Exception != null ? read.Exception.GetBaseException().Message : "cancelled"));
                done(null, "read failed");
                return;
            }

            List<Row> rows = new List<Row>();
            foreach (DocumentSnapshot doc in read.Result.Documents)
            {
                Dictionary<string, object> d = doc.ToDictionary();
                Row row = new Row();
                row.rank = rows.Count + 1;
                row.name = d.ContainsKey("name") ? d["name"].ToString() : "?";
                row.score = d.ContainsKey("score") ? System.Convert.ToInt32(d["score"]) : 0;
                row.mine = doc.Id == myId;
                rows.Add(row);
            }
            done(rows, null);
        });
    }
}
