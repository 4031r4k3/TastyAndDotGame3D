using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Ingredient : MonoBehaviour
{
    [Header("Точки стыка (в локальных координатах)")]
    [Tooltip("Низ ингредиента — куда он садится на другой ингредиент")]
    [SerializeField] private Vector3 _bottomAttachLocal = new Vector3(0f, -0.5f, 0f);
    [Tooltip("Верх ингредиента — куда сядет следующий ингредиент")]
    [SerializeField] private Vector3 _topAttachLocal = new Vector3(0f, 0.5f, 0f);

    [Header("Магнит")]
    [SerializeField] private float _magnetRadius = 0.4f;
    [SerializeField] private float _snapDistance = 0.12f;
    [SerializeField] private float _magnetSpeed = 6f;
    [SerializeField] private float _alignRotationSpeed = 5f;
    [SerializeField] private LayerMask _ingredientLayerMask;

    [Header("FixedJoint")]
    [SerializeField] private float _breakForce = 800f;
    [SerializeField] private float _breakTorque = 800f;

    private Rigidbody _rigidbody;
    private FixedJoint _attachedJoint;
    private Ingredient _attachedTo;

    public bool IsAttached => _attachedJoint != null;
    public Ingredient AttachedTo => _attachedTo;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        if (IsAttached) return;
        // Если игрок что-то держит (ЛКМ) — магнит не работает,
        // чтобы не конфликтовать с IngredientTaker.
        if (Input.GetMouseButton(0)) return;

        Ingredient target = FindMagnetTarget();
        if (target == null) return;

        // Стягивается тот, кто выше — он опускается на нижний
        if (_rigidbody.position.y <= target._rigidbody.position.y) return;

        Vector3 targetTop = target.GetTopAttachWorld();
        Vector3 currentBottom = transform.TransformPoint(_bottomAttachLocal);
        Vector3 snapPosition = _rigidbody.position + (targetTop - currentBottom);
        float distance = Vector3.Distance(_rigidbody.position, snapPosition);

        if (distance < _snapDistance)
        {
            SnapTo(target);
            return;
        }

        if (distance < _magnetRadius)
        {
            Vector3 toTarget = snapPosition - _rigidbody.position;

            float speedFactor = Mathf.Clamp01(distance / _magnetRadius);
            Vector3 desiredVelocity = toTarget.normalized * _magnetSpeed * speedFactor;

            _rigidbody.linearVelocity = Vector3.Lerp(_rigidbody.linearVelocity, desiredVelocity, 0.5f);

            AlignRotationTo(target);
        }
    }

    private void AlignRotationTo(Ingredient target)
    {
        Quaternion deltaRotation = target.transform.rotation * Quaternion.Inverse(_rigidbody.rotation);
        deltaRotation.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f) angle -= 360f;

        if (Mathf.Abs(angle) > 0.1f)
        {
            Vector3 desiredAngular = axis * (angle * Mathf.Deg2Rad) * _alignRotationSpeed;
            _rigidbody.angularVelocity = Vector3.Lerp(_rigidbody.angularVelocity, desiredAngular, 0.5f);
        }
        else
        {
            _rigidbody.angularVelocity = Vector3.zero;
        }
    }

    private Ingredient FindMagnetTarget()
    {
        Collider[] hits = Physics.OverlapSphere(_rigidbody.position, _magnetRadius, _ingredientLayerMask);
        Ingredient closest = null;
        float closestDist = float.MaxValue;

        foreach (Collider hit in hits)
        {
            if (hit.attachedRigidbody == _rigidbody) continue;

            Ingredient other = hit.GetComponentInParent<Ingredient>();
            if (other == null || other == this) continue;
            if (other._rigidbody.position.y >= _rigidbody.position.y) continue;

            float dist = Vector3.Distance(
                transform.TransformPoint(_bottomAttachLocal),
                other.GetTopAttachWorld()
            );

            if (dist < closestDist && dist < _magnetRadius)
            {
                closestDist = dist;
                closest = other;
            }
        }
        return closest;
    }

    private void SnapTo(Ingredient target)
    {
        // Сначала поворот, потом позиция — чтобы нижняя точка легла ровно на верхнюю
        _rigidbody.rotation = target.transform.rotation;
        Vector3 delta = target.GetTopAttachWorld() - transform.TransformPoint(_bottomAttachLocal);
        _rigidbody.position += delta;

        _rigidbody.linearVelocity = Vector3.zero;
        _rigidbody.angularVelocity = Vector3.zero;

        _attachedJoint = gameObject.AddComponent<FixedJoint>();
        _attachedJoint.connectedBody = target._rigidbody;
        _attachedJoint.breakForce = _breakForce;
        _attachedJoint.breakTorque = _breakTorque;
        _attachedTo = target;

        // Чтобы соединённые ингредиенты не боролись друг с другом коллизиями
        SetCollisionBetween(target, false);
    }

    private void SetCollisionBetween(Ingredient other, bool ignore)
    {
        if (other == null) return;
        Collider[] myColliders = GetComponentsInChildren<Collider>();
        Collider[] otherColliders = other.GetComponentsInChildren<Collider>();
        foreach (Collider mine in myColliders)
        {
            foreach (Collider theirs in otherColliders)
            {
                Physics.IgnoreCollision(mine, theirs, ignore);
            }
        }
    }

    private void OnJointBreak(float breakForce)
    {
        SetCollisionBetween(_attachedTo, true);
        _attachedJoint = null;
        _attachedTo = null;
    }

    public Vector3 GetTopAttachWorld() => transform.TransformPoint(_topAttachLocal);
    public Vector3 GetBottomAttachWorld() => transform.TransformPoint(_bottomAttachLocal);

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(GetBottomAttachWorld(), 0.03f);
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(GetTopAttachWorld(), 0.03f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, _magnetRadius);
    }
}