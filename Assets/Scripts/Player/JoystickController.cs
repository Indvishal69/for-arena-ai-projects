using UnityEngine;
using UnityEngine.EventSystems;
using System;

/// <summary>
/// JoystickController.cs - Virtual joystick for mobile touch input.
/// 
/// Features:
/// - Drag to move, release to return to center
/// - Smooth input with dead zone
/// - Visual feedback with background and thumb images
/// - Works with mouse (for editor testing) and touch
/// </summary>
public class JoystickController : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    #region ─── EVENTS ──────────────────────────────────────────
    /// <summary>Fired every frame with the current joystick input vector</summary>
    public event Action<Vector2> OnJoystickInput;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Joystick Visuals")]
    [SerializeField] private RectTransform background;
    [SerializeField] private RectTransform thumb;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Settings")]
    [SerializeField] private float handleRange = 1f;
    [SerializeField] private float deadZone = 0.1f;
    [SerializeField] private float alphaWhenIdle = 0.3f;
    [SerializeField] private float alphaWhenActive = 0.8f;
    [SerializeField] private float fadeSpeed = 5f;

    [Header("Position")]
    [SerializeField] private Vector2 anchorPosition; // Normalized (0-1) position on screen
    [SerializeField] private float joystickSize = 150f; // Pixels
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private Vector2 _input = Vector2.zero;
    private Vector2 _startPosition;
    private Camera _uiCamera;
    private bool _isDragging;
    private float _targetAlpha;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public Vector2 InputValue => _input;
    public bool IsActive => _isDragging;
    public bool IsIdle => !_isDragging;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Start()
    {
        InitializeJoystick();
    }

    private void Update()
    {
        // Fade joystick in/out smoothly
        if (canvasGroup != null)
        {
            canvasGroup.alpha = Mathf.Lerp(
                canvasGroup.alpha,
                _targetAlpha,
                Time.deltaTime * fadeSpeed
            );
        }
    }

    /// <summary>
    /// Sets up joystick position and size based on screen.
    /// </summary>
    private void InitializeJoystick()
    {
        if (background == null) return;

        _uiCamera = GetComponentInParent<Canvas>()?.worldCamera ?? Camera.main;

        // Position at bottom-left area of screen
        RectTransform canvasRect = GetComponentInParent<Canvas>()?.GetComponent<RectTransform>();
        if (canvasRect != null && anchorPosition == Vector2.zero)
        {
            anchorPosition = new Vector2(
                joystickSize * 1.5f, // X: offset from left
                joystickSize * 1.5f  // Y: offset from bottom
            );
        }

        // Set size
        background.sizeDelta = Vector2.one * joystickSize;
        if (thumb != null)
            thumb.sizeDelta = Vector2.one * (joystickSize * 0.5f);

        // Set initial alpha
        _targetAlpha = alphaWhenIdle;
        if (canvasGroup != null)
            canvasGroup.alpha = alphaWhenIdle;

        // Record start position
        _startPosition = background.anchoredPosition;
    }
    #endregion

    #region ─── INPUT HANDLING ──────────────────────────────────
    public void OnPointerDown(PointerEventData eventData)
    {
        _isDragging = true;
        _targetAlpha = alphaWhenActive;

        // Move background to touch position if dynamic joystick
        // For fixed joystick, keep position

        OnDrag(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        _isDragging = false;
        _targetAlpha = alphaWhenIdle;

        // Reset input
        _input = Vector2.zero;
        if (thumb != null)
            thumb.anchoredPosition = Vector2.zero;

        OnJoystickInput?.Invoke(Vector2.zero);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_isDragging || background == null) return;

        Vector2 position;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            background,
            eventData.position,
            _uiCamera,
            out position
        );

        // Clamp to background radius
        position = Vector2.ClampMagnitude(position, background.sizeDelta.x * 0.5f);

        // Apply dead zone
        if (position.magnitude < deadZone * (background.sizeDelta.x * 0.5f))
        {
            position = Vector2.zero;
        }

        // Move thumb visual
        if (thumb != null)
            thumb.anchoredPosition = position;

        // Calculate normalized input (-1 to 1)
        _input = position / (background.sizeDelta.x * 0.5f);
        _input = Vector2.ClampMagnitude(_input, 1f);

        OnJoystickInput?.Invoke(_input);
    }
    #endregion

    #region ─── UTILITY ─────────────────────────────────────────
    /// <summary>
    /// Shows or hides the joystick visually.
    /// </summary>
    public void SetVisible(bool visible)
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = visible ? alphaWhenIdle : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
        }
        else
        {
            gameObject.SetActive(visible);
        }
    }

    /// <summary>
    /// Resets the joystick to idle state.
    /// </summary>
    public void ResetJoystick()
    {
        _isDragging = false;
        _input = Vector2.zero;
        _targetAlpha = alphaWhenIdle;
        if (thumb != null)
            thumb.anchoredPosition = Vector2.zero;
    }
    #endregion
}
