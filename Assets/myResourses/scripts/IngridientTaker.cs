using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class IngredientTaker : MonoBehaviour
{
    [SerializeField] private float dragHeightOffset = 0f;
    [SerializeField] private bool resetVelocityOnDrop = true;

    private Rigidbody rb;
    private Camera mainCamera;
    private float distanceToCamera;
    private Vector3 offset;
    private bool isDragging;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        mainCamera = Camera.main;
    }

    private void OnMouseDown()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return;

        isDragging = true;

        // Дистанция от камеры вдоль её взгляда, чтобы объект не улетал в камеру
        distanceToCamera = Vector3.Dot(
            transform.position - mainCamera.transform.position,
            mainCamera.transform.forward
        );

        Vector3 mouseWorld = mainCamera.ScreenToWorldPoint(
            new Vector3(Input.mousePosition.x, Input.mousePosition.y, distanceToCamera)
        );

        offset = transform.position - mouseWorld;

        rb.isKinematic = true;
        rb.useGravity = false;
    }

    private void OnMouseDrag()
    {
        if (!isDragging || mainCamera == null) return;

        Vector3 mouseWorld = mainCamera.ScreenToWorldPoint(
            new Vector3(Input.mousePosition.x, Input.mousePosition.y, distanceToCamera)
        );

        Vector3 targetPos = mouseWorld + offset;
        targetPos.y += dragHeightOffset;

        transform.position = targetPos;
    }

    private void OnMouseUp()
    {
        Drop();
    }

    private void OnDisable()
    {
        if (isDragging) Drop();
    }

    private void Drop()
    {
        if (!isDragging) return;
        isDragging = false;

        rb.isKinematic = false;
        rb.useGravity = true;

        if (resetVelocityOnDrop)
        {
            rb.linearVelocity = Vector3.zero; // Unity 6
            rb.angularVelocity = Vector3.zero;
        }
    }
}