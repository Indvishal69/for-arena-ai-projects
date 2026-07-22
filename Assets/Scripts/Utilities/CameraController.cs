using UnityEngine;
using System;
using System.Collections;

/// <summary>
/// CameraController.cs - Manages the 2.5D top-down isometric camera.
/// Handles zoom, pan, and special event transitions.
/// 
/// Features:
/// - Zoom in/out with pinch or buttons
/// - Smooth follow player
/// - Transition to special views (construction, events)
/// - Portrait mode locked
/// </summary>
public class CameraController : MonoBehaviour
{
    #region ─── EVENTS ──────────────────────────────────────────
    public event Action OnCameraMoveStarted;
    public event Action OnCameraMoveCompleted;
    #endregion

    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Follow Settings")]
    [SerializeField] private Transform target; // Player to follow
    [SerializeField] private Vector3 followOffset = new Vector3(0f, 2f, -10f);
    [SerializeField] private float followSmoothSpeed = 5f;

    [Header("Zoom Settings")]
    [SerializeField] private float zoomMin = 3f;
    [SerializeField] private float zoomMax = 10f;
    [SerializeField] private float defaultZoom = 7f;
    [SerializeField] private float zoomSpeed = 2f;
    [SerializeField] private float zoomSmoothSpeed = 4f;

    [Header("Bounds")]
    [SerializeField] private Vector2 boundsMin = new Vector2(-10f, -10f);
    [SerializeField] private Vector2 boundsMax = new Vector2(10f, 10f);
    [SerializeField] private bool enableBounds = true;

    [Header("Transitions")]
    [SerializeField] private float transitionDuration = 1f;

    [Header("Zoom UI")]
    [SerializeField] private bool enablePinchZoom = true;
    [SerializeField] private float pinchZoomSensitivity = 0.01f;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private Camera _camera;
    private float _currentZoom;
    private float _targetZoom;
    private bool _isTransitioning;
    private Coroutine _transitionCoroutine;
    private Vector3 _velocity = Vector3.zero;
    // Pinch zoom
    private float _previousPinchDistance;
    private bool _isPinching;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public float CurrentZoom => _currentZoom;
    public bool IsTransitioning => _isTransitioning;
    public Camera Camera => _camera;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Awake()
    {
        _camera = GetComponent<Camera>();
        if (_camera == null)
            _camera = Camera.main;

        _currentZoom = defaultZoom;
        _targetZoom = defaultZoom;

        // Update camera orthographic size
        _camera.orthographicSize = _currentZoom;
    }

    private void Start()
    {
        // Find player if not set
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag(Constants.TAG_PLAYER);
            if (player != null)
                target = player.transform;
        }
    }

    private void Update()
    {
        if (_isTransitioning) return;

        HandleZoomInput();
    }

    private void LateUpdate()
    {
        if (_isTransitioning) return;

        FollowTarget();
        ApplyZoom();
        ApplyBounds();
    }

    /// <summary>
    /// Smoothly follows the target.
    /// </summary>
    private void FollowTarget()
    {
        if (target == null) return;

        Vector3 targetPosition = target.position + followOffset;
        transform.position = Vector3.SmoothDamp(
            transform.position,
            targetPosition,
            ref _velocity,
            1f / followSmoothSpeed
        );
    }

    /// <summary>
    /// Smoothly applies zoom changes.
    /// </summary>
    private void ApplyZoom()
    {
        if (Mathf.Abs(_camera.orthographicSize - _targetZoom) > 0.01f)
        {
            _currentZoom = Mathf.Lerp(
                _currentZoom,
                _targetZoom,
                Time.deltaTime * zoomSmoothSpeed
            );
            _camera.orthographicSize = _currentZoom;
        }
    }

    /// <summary>
    /// Clamps camera position within bounds.
    /// </summary>
    private void ApplyBounds()
    {
        if (!enableBounds) return;

        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, boundsMin.x, boundsMax.x);
        pos.y = Mathf.Clamp(pos.y, boundsMin.y, boundsMax.y);
        transform.position = pos;
    }
    #endregion

    #region ─── ZOOM ────────────────────────────────────────────
    /// <summary>
    /// Handles zoom input (scroll wheel or pinch).
    /// </summary>
    private void HandleZoomInput()
    {
        // Mouse scroll
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.01f)
        {
            _targetZoom = Mathf.Clamp(
                _targetZoom - scroll * zoomSpeed,
                zoomMin,
                zoomMax
            );
        }

        // Touch pinch
        if (enablePinchZoom && Input.touchCount == 2)
        {
            Touch touch0 = Input.GetTouch(0);
            Touch touch1 = Input.GetTouch(1);

            if (touch0.phase == TouchPhase.Began || touch1.phase == TouchPhase.Began)
            {
                _previousPinchDistance = Vector2.Distance(touch0.position, touch1.position);
                _isPinching = true;
            }
            else if (touch0.phase == TouchPhase.Moved || touch1.phase == TouchPhase.Moved)
            {
                float currentDistance = Vector2.Distance(touch0.position, touch1.position);
                float delta = currentDistance - _previousPinchDistance;

                _targetZoom = Mathf.Clamp(
                    _targetZoom - delta * pinchZoomSensitivity,
                    zoomMin,
                    zoomMax
                );

                _previousPinchDistance = currentDistance;
            }
            else if (touch0.phase == TouchPhase.Ended || touch1.phase == TouchPhase.Ended)
            {
                _isPinching = false;
            }
        }
    }

    /// <summary>
    /// Sets zoom level directly.
    /// </summary>
    public void SetZoom(float zoom)
    {
        _targetZoom = Mathf.Clamp(zoom, zoomMin, zoomMax);
    }

    /// <summary>
    /// Resets zoom to default.
    /// </summary>
    public void ResetZoom()
    {
        _targetZoom = defaultZoom;
    }
    #endregion

    #region ─── TRANSITIONS ─────────────────────────────────────
    /// <summary>
    /// Moves camera to a specific position (for expansion events).
    /// </summary>
    public IEnumerator MoveToPosition(Vector3 targetPos, float duration)
    {
        if (_transitionCoroutine != null)
            StopCoroutine(_transitionCoroutine);

        _transitionCoroutine = StartCoroutine(TransitionRoutine(targetPos, _targetZoom, duration));
        yield return _transitionCoroutine;
    }

    /// <summary>
    /// Moves camera with a specific zoom.
    /// </summary>
    public IEnumerator MoveToPosition(Vector3 targetPos, float targetZoom, float duration)
    {
        if (_transitionCoroutine != null)
            StopCoroutine(_transitionCoroutine);

        _transitionCoroutine = StartCoroutine(TransitionRoutine(targetPos, targetZoom, duration));
        yield return _transitionCoroutine;
    }

    /// <summary>
    /// Returns camera to default follow position and zoom.
    /// </summary>
    public IEnumerator ReturnToDefault(float duration)
    {
        if (target != null)
        {
            Vector3 defaultPos = target.position + followOffset;
            yield return MoveToPosition(defaultPos, defaultZoom, duration);
        }
    }

    /// <summary>
    /// Smooth transition coroutine.
    /// </summary>
    private IEnumerator TransitionRoutine(Vector3 targetPos, float targetZoom, float duration)
    {
        _isTransitioning = true;
        OnCameraMoveStarted?.Invoke();

        Vector3 startPos = transform.position;
        float startZoom = _camera.orthographicSize;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            t = Mathf.SmoothStep(0f, 1f, t); // Smooth easing

            transform.position = Vector3.Lerp(startPos, targetPos, t);
            _camera.orthographicSize = Mathf.Lerp(startZoom, targetZoom, t);
            _currentZoom = _camera.orthographicSize;
            _targetZoom = targetZoom;

            yield return null;
        }

        transform.position = targetPos;
        _camera.orthographicSize = targetZoom;
        _currentZoom = targetZoom;
        _targetZoom = targetZoom;

        _isTransitioning = false;
        _transitionCoroutine = null;
        OnCameraMoveCompleted?.Invoke();
    }
    #endregion

    #region ─── GIZMOS ──────────────────────────────────────────
    private void OnDrawGizmos()
    {
        if (!enableBounds) return;

        Gizmos.color = Color.cyan;
        Vector3 center = (boundsMin + boundsMax) / 2f;
        Vector3 size = boundsMax - boundsMin;
        Gizmos.DrawWireCube(new Vector3(center.x, center.y, 0f), new Vector3(size.x, size.y, 0f));
    }
    #endregion
}
