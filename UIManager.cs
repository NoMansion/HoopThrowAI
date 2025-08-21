using TMPro;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    public TextMeshProUGUI attemptText;
    public TextMeshProUGUI streakText;
    public TextMeshProUGUI highStreakText;

    private int attemptCount = 0;
    private int currentStreak = 0;
    private int highStreak = 0;
    private int highStreakAttempt = 0;

    public void OnNewEpisode()
    {
        attemptCount++;
        currentStreak = 0;
        UpdateUI();
    }

    public void OnScore()
    {
        currentStreak++;
        if (currentStreak > highStreak)
        {
            highStreak = currentStreak;
            highStreakAttempt = attemptCount;
        }
        UpdateUI();
    }

    public void MaintainStreak()
    {
        UpdateUI();
    }

    public void UpdateUI()
    {
        attemptText.text = $"Attempt: {attemptCount}";
        streakText.text = $"Streak: {currentStreak}";

        if (highStreak > 0)
        {
            highStreakText.text = $"Best: {highStreak}";
        }
        else
        {
            highStreakText.text = "Best: 0";
        }
    }
}
