using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// TutorialUI.cs - First-time user experience (FTUE) tutorial system.
/// Walks players through the basics step by step with arrows and text.
/// 
/// Steps:
/// 1. Welcome + Walk to storage
/// 2. Pick up items
/// 3. Stock shelves
/// 4. Serve customer
/// 5. Collect money
/// 6. Expand store
/// </summary>
public class TutorialUI : MonoBehaviour
{
    [System.Serializable]
    public class TutorialStep
    {
        public string instruction;
        public Vector3 arrowTarget; // World position for arrow
        public GameObject targetObject; // Highlighted object
        public float highlightScale = 1.2f;
        public bool waitForInteraction;
        public float autoAdvanceDelay = 0f; // 0 = wait for player action
    }

    [Header("UI")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private TextMeshProUGUI instructionText;
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private Transform arrowParent;
    [SerializeField] private GameObject tapAnywhereOverlay;

    [Header("Tutorial Steps")]
    [SerializeField] private TutorialStep[] steps;

    [Header("Settings")]
    [SerializeField] private bool showTutorial = true;

    private int _currentStep = 0;
    private GameObject _arrowInstance;
    private Coroutine _tutorialCoroutine;
    private bool _stepCompleted;

    private void Start()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsFirstLaunch && showTutorial)
        {
            StartTutorial();
        }
    }

    /// <summary>
    /// Starts the tutorial sequence.
    /// </summary>
    public void StartTutorial()
    {
        if (steps == null || steps.Length == 0) return;

        _currentStep = 0;
        GameManager.Instance.IsTutorialActive = true;
        GameManager.Instance.SetState(GameManager.GameState.Playing);

        if (tutorialPanel != null)
            tutorialPanel.SetActive(true);

        ShowStep(_currentStep);
    }

    /// <summary>
    /// Shows a specific tutorial step.
    /// </summary>
    private void ShowStep(int stepIndex)
    {
        if (stepIndex < 0 || stepIndex >= steps.Length)
        {
            CompleteTutorial();
            return;
        }

        var step = steps[stepIndex];
        _stepCompleted = false;

        // Update instruction text
        if (instructionText != null)
            instructionText.text = step.instruction;

        // Show arrow pointing to target
        if (arrowPrefab != null)
        {
            if (_arrowInstance != null)
                Destroy(_arrowInstance);

            if (step.targetObject != null)
            {
                _arrowInstance = Instantiate(arrowPrefab, arrowParent);
                _arrowInstance.transform.position = step.targetObject.transform.position + Vector3.up * 2f;
            }
            else if (step.arrowTarget != Vector3.zero)
            {
                _arrowInstance = Instantiate(arrowPrefab, arrowParent);
                _arrowInstance.transform.position = step.arrowTarget + Vector3.up * 2f;
            }
        }

        // Highlight target object
        if (step.targetObject != null)
        {
            // Add highlight effect (pulsing scale, outline, etc.)
            StartCoroutine(HighlightObject(step.targetObject, step.highlightScale));
        }

        // Auto-advance or wait
        if (step.autoAdvanceDelay > 0f)
        {
            StartCoroutine(AutoAdvanceRoutine(step.autoAdvanceDelay));
        }
    }

    /// <summary>
    /// Marks the current step as completed and advances.
    /// </summary>
    public void CompleteStep()
    {
        if (_stepCompleted) return;
        _stepCompleted = true;

        _currentStep++;
        ShowStep(_currentStep);
    }

    /// <summary>
    /// Completes the tutorial entirely.
    /// </summary>
    private void CompleteTutorial()
    {
        GameManager.Instance.IsTutorialActive = false;

        if (tutorialPanel != null)
            tutorialPanel.SetActive(false);

        if (_arrowInstance != null)
            Destroy(_arrowInstance);

        Debug.Log("[Tutorial] Tutorial completed!");
    }

    /// <summary>
    /// Skips the tutorial.
    /// </summary>
    public void SkipTutorial()
    {
        CompleteTutorial();
    }

    /// <summary>
    /// Highlights an object with pulsing effect.
    /// </summary>
    private IEnumerator HighlightObject(GameObject obj, float scale)
    {
        Vector3 originalScale = obj.transform.localScale;
        float duration = 0.5f;

        while (_currentStep < steps.Length && obj != null)
        {
            float t = Mathf.PingPong(Time.time, duration);
            float s = Mathf.Lerp(1f, scale, t / duration);
            obj.transform.localScale = originalScale * s;
            yield return null;
        }

        if (obj != null)
            obj.transform.localScale = originalScale;
    }

    /// <summary>
    /// Auto-advances after a delay.
    /// </summary>
    private IEnumerator AutoAdvanceRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        CompleteStep();
    }

    /// <summary>
    /// Called when player enters interaction zone (from PlayerController event).
    /// </summary>
    public void OnPlayerEnteredZone(InteractionZone zone)
    {
        var step = steps[_currentStep];
        if (step.targetObject == zone.gameObject)
        {
            CompleteStep();
        }
    }

    /// <summary>
    /// Called when player picks up item.
    /// </summary>
    public void OnPlayerPickedUpItem()
    {
        // Check if current step is about picking up
        if (_currentStep == 1) // Step index for pickup
            CompleteStep();
    }

    /// <summary>
    /// Called when player places item.
    /// </summary>
    public void OnPlayerPlacedItem()
    {
        if (_currentStep == 2) // Step index for placing
            CompleteStep();
    }
}
