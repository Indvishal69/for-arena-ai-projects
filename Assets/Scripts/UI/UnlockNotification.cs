using UnityEngine;
using TMPro;

/// <summary>
/// UnlockNotification.cs - UI popup when a new feature is unlocked.
/// Shows feature name, description, and visual effect.
/// </summary>
public class UnlockNotification : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private Animator animator;
    [SerializeField] private ParticleSystem sparkleEffect;

    /// <summary>
    /// Shows the unlock notification.
    /// </summary>
    public void Show(string featureName, string description)
    {
        if (titleText != null)
            titleText.text = $"🔓 {featureName} Unlocked!";

        if (descriptionText != null)
            descriptionText.text = description;

        if (animator != null)
            animator.SetTrigger("Show");

        if (sparkleEffect != null)
            sparkleEffect.Play();
    }
}
