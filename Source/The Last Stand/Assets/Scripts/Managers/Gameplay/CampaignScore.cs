using UnityEngine;

/// Per-attempt results. Only the highest star count survives a level restart.
public sealed class CampaignScore
{
    public const int HealthGoal = 50;
    public const int AccuracyGoal = 65;
    public int Shots { get; private set; }
    public int Hits { get; private set; }
    public int Kills { get; private set; }
    public int TrapKills { get; private set; }
    public int Accuracy => Shots == 0 ? 0 : 100 * Hits / Shots;

    public void Fired() => Shots++;
    public void Hit() => Hits++;
    public void Killed(bool byTrap)
    {
        Kills++;
        if (byTrap) TrapKills++;
    }

    /// The completion star and two independent performance goals apply on victory only.
    public int Stars(int health) => 1 + (health >= HealthGoal ? 1 : 0) + (Accuracy >= AccuracyGoal ? 1 : 0);

    public static string Key(string level) => level + ".stars";

    /// Preserve completion from saves made before the game awarded stars.
    public static int Best(string level) => PlayerPrefs.GetInt(Key(level), PlayerPrefs.HasKey(level) ? 1 : 0);

    public void SaveWin(string level, int health)
    {
        int best = Mathf.Max(Best(level), Stars(health));
        PlayerPrefs.SetString(level, "done");
        PlayerPrefs.SetInt(Key(level), best);
        PlayerPrefs.Save();
    }
}
