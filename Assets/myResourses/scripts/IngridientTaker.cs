using UnityEngine;

[RequireComponent(typeof(Camera))]
public class IngredientTaker : MonoBehaviour
{
    [Header("Захват ингредиентов")]
    [SerializeField] private LayerMask _ingredientLayerMask;
    [SerializeField] private float _grabDistance = 15f;
    [SerializeField] private float _boundsPadding = 0.05f;

    [Header("Плавное следование")]
    [SerializeField] private float _followSpeed = 15f;       // Пропорциональный коэффициент скорости
    [SerializeField] private float _maxSpeed = 25f;          // Максимальная скорость
    [SerializeField] private float _angularDamping = 0.85f;  // Гашение вращения

    [Header("Глубина (колесо мыши)")]
    [SerializeField] private float _scrollDepthSpeed = 0.5f;
    [SerializeField] private float _minGrabDepth = 2f;
    [SerializeField] private float _maxGrabDepth = 20f;

    [Header("Защита от ухода под стол")]
    [SerializeField] private LayerMask _floorLayerMask;      // Слой стола
    [SerializeField] private float _minHeightAboveSurface = 0.1f;
    [SerializeField] private float _minHeightFallback = 0.1f;

    [Header("Плавное отпускание")]
    [SerializeField] private float _releaseVelocityDamping = 0.2f;

    private Camera _camera;
    private Rigidbody _heldRigidbody;
    private float _currentGrabDepth;

    private void Awake()
    {
        _camera = GetComponent<Camera>();
        if (_camera == null)
            _camera = Camera.main;
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
            TryGrabIngredient();
        else if (Input.GetMouseButtonUp(0))
            ReleaseIngredient();

        HandleScroll();
    }

    private void FixedUpdate()
    {
        if (_heldRigidbody == null) return;

        Vector3 targetPosition = GetTargetPosition();
        Vector3 toTarget = targetPosition - _heldRigidbody.position;

        // Пропорциональный регулятор: чем дальше цель — тем быстрее тело.
        // Скорость перезаписываем каждый шаг, поэтому гравитация не накапливается
        // и ингредиент не «сползает» с мыши.
        Vector3 desiredVelocity = toTarget * _followSpeed;

        if (desiredVelocity.sqrMagnitude > _maxSpeed * _maxSpeed)
            desiredVelocity = desiredVelocity.normalized * _maxSpeed;

        _heldRigidbody.linearVelocity = desiredVelocity;

        // Гасим вращение, чтобы ингредиент не кувыркался
        _heldRigidbody.angularVelocity *= _angularDamping;
    }

    private void HandleScroll()
    {
        if (_heldRigidbody == null) return;

        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.01f)
        {
            _currentGrabDepth = Mathf.Clamp(
                _currentGrabDepth - scroll * _scrollDepthSpeed,
                _minGrabDepth,
                _maxGrabDepth
            );
        }
    }

    private void TryGrabIngredient()
    {
        Ray ray = _camera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, _grabDistance, _ingredientLayerMask))
        {
            Rigidbody rb = hit.collider.attachedRigidbody;
            if (rb != null && !rb.isKinematic)
            {
                _heldRigidbody = rb;

                _currentGrabDepth = Mathf.Clamp(
                    Vector3.Dot(rb.position - _camera.transform.position, _camera.transform.forward),
                    _minGrabDepth,
                    _maxGrabDepth
                );

                // Чистый захват: убираем накопленную скорость (например, если ингредиент катился)
                _heldRigidbody.linearVelocity = Vector3.zero;
                _heldRigidbody.angularVelocity = Vector3.zero;

                _heldRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }
        }
    }

    private void ReleaseIngredient()
    {
        if (_heldRigidbody == null) return;

        // Плавное отпускание: гасим остаточную скорость, чтобы не было «выстрела»
        _heldRigidbody.linearVelocity *= _releaseVelocityDamping;
        _heldRigidbody.angularVelocity *= _releaseVelocityDamping;

        _heldRigidbody.collisionDetectionMode = CollisionDetectionMode.Discrete;
        _heldRigidbody = null;
    }

    private Vector3 GetTargetPosition()
    {
        Vector3 mousePosition = new Vector3(Input.mousePosition.x, Input.mousePosition.y, _currentGrabDepth);
        Vector3 worldPosition = _camera.ScreenToWorldPoint(mousePosition);

        // Ограничение по экрану
        Vector3 viewportPosition = _camera.WorldToViewportPoint(worldPosition);
        viewportPosition.x = Mathf.Clamp(viewportPosition.x, _boundsPadding, 1f - _boundsPadding);
        viewportPosition.y = Mathf.Clamp(viewportPosition.y, _boundsPadding, 1f - _boundsPadding);
        Vector3 clampedPosition = _camera.ViewportToWorldPoint(viewportPosition);

        // Не даём уйти под стол: рейкаст вниз от целевой точки ищет реальную поверхность
        Vector3 rayStart = clampedPosition + Vector3.up * 5f;
        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit floorHit, 20f, _floorLayerMask))
        {
            clampedPosition.y = Mathf.Max(clampedPosition.y, floorHit.point.y + _minHeightAboveSurface);
        }
        else
        {
            // Фолбэк, если под ингредиентом нет ничего на слое _floorLayerMask
            clampedPosition.y = Mathf.Max(clampedPosition.y, _minHeightFallback);
        }

        return clampedPosition;
    }
}