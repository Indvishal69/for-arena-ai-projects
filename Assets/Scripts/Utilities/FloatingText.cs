using UnityEngine;
using System.Collections;

/// <summary>
/// FloatingText.cs - Floating text effect for damage numbers style.
/// Shows "+₹25" above items when money is collected, etc.
/// </summary>
public class FloatingText : MonoBehaviour, IPoolable
{
    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [SerializeField] private TMPro.TextMeshPro textMesh;
    [SerializeField] private float floatSpeed = 1f;
    [SerializeField] private float fadeDuration = 1.5f;
    [SerializeField] private float lifetime = 2f;
    [SerializeField] private AnimationCurve scaleCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private Vector3 _startPosition;
    private float _elapsed;
    private Coroutine _animationRoutine;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Awake()
    {
        if (textMesh == null)
            textMesh = GetComponent<TMPro.TextMeshPro>();
    }
    #endregion

    #region ─── PUBLIC API ─────────────────────────────────────
    /// <summary>
    /// Shows the floating text with given content.
    /// </summary>
    public void Show(string text, Color color)
    {
        if (textMesh != null)
        {
            textMesh.text = text;
            textMesh.color = color;
        }

        _startPosition = transform.position;
        _elapsed = 0f;

        if (_animationRoutine != null)
            StopCoroutine(_animationRoutine);
        _animationRoutine = StartCoroutine(AnimationRoutine());
    }

    /// <summary>
    /// Shows text with default white color.
    /// </summary>
    public void Show(string text)
    {
        Show(text, Color.white);
    }

    /// <summary>
    /// Shows money text with green color.
    /// </summary>
    public void ShowMoney(int amount)
    {
        string prefix = amount >= 0 ? "+" : "-";
        Show($"{prefix}{Constants.CURRENCY_SYMBOL}{Mathf.Abs(amount)}", 
             amount >= 0 ? Color.green : Color.red);
    }
    #endregion

    #region ─── ANIMATION ───────────────────────────────────────
    private IEnumerator AnimationRoutine()
    {
        float startAlpha = 1f;

        while (_elapsed < lifetime)
        {
            _elapsed += Time.deltaTime;
            float t = _elapsed / lifetime;

            // Float upward
            transform.position = _startPosition + Vector3.up * (t * floatSpeed);

            // Fade out
            if (textMesh != null)
            {
                Color color = textMesh.color;
                color.a = Mathf.Lerp(startAlpha, 0f, t / (fadeDuration / lifetime));
                textMesh.color = color;

                // Scale effect
                transform.localScale = Vector3.one * scaleCurve.Evaluate(t);
            }

            yield return null;
        }

        // Return to pool
        if (GameManager.Instance?.ObjectPool != null)
            GameManager.Instance.ObjectPool.Despawn(gameObject);
        else
            Destroy(gameObject);
    }
    #endregion

    #region ─── IPoolable ───────────────────────────────────────
    public void OnSpawn()
    {
        // Reset state
        _elapsed = 0f;
        if (textMesh != null)
        {
            Color c = textMesh.color;
            c.a = 1f;
            textMesh.color = c;
        }
        transform.localScale = Vector3.one;
    }

    public void OnDespawn()
    {
        if (_animationRoutine != null)
            StopCoroutine(_animationRoutine);
    }
    #endregion
}
