using UnityEngine;

public class OnBossDeath : MonoBehaviour
{


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    public void BossDied()
    {
        if (SteamStatsAndAchievements.Initialized)
        {
            SteamStatsAndAchievements.Instance.AddToStat(SteamStatsAndAchievements.Stat.STAT_GAMES_WON, 1);
        }

        RunManager.Instance.statsHolder.outcome = true;

        LevelLoading.Instance.LoadMainMenu();
    }
}
