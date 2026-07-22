using UnityEngine;
using TMPro;

/// <summary>
/// AchievementNotification.cs - UI popup when an achievement is unlocked.
/// Displays achievement title, description, and rewards.
/// </summary>
public class AchievementNotification : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private TextMeshProUGUI rewardText;
    [SerializeField] private Animator animator;

    /// <summary>
    /// Shows the achievement notification with data.
    /// </summary>
    public void Show(AchievementManager.Achievement achievement)
    {
        if (titleText != null)
            titleText.text = $"🏆 {achievement.title}";

        if (descriptionText != null)
            descriptionText.text = achievement.description;

        if (rewardText != null)
        {
            string rewards = "";
            if (achievement.coinReward > 0)
                rewards += $"{Constants.CURRENCY_SYMBOL}{achievement.coinReward} ";
            if (achievement.gemReward > 0)
                rewards += $"💎{achievement.gemReward} ";
            rewardText.text = rewards;
        }

        if (animator != null)
            animator.SetTrigger("Show");
    }
}
