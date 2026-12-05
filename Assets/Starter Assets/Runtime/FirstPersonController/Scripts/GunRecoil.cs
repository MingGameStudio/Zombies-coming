using UnityEngine;

public class GunRecoil : MonoBehaviour
{
<<<<<<< HEAD
    [Tooltip("Gun to move in its parent's local space. Leave unassigned to use this object.")]
    public Transform target;

    [Min(0f)]
    [Tooltip("Backward movement along local Z added by each shot, in units.")]
    public float recoilDistance = 0.05f;

    [Min(0f)]
    [Tooltip("Recovery speed in units per second.")]
    public float recoverySpeed = 0.5f;

    [Min(0f)]
    [Tooltip("Maximum accumulated recoil distance in units.")]
    public float maxRecoil = 0.2f;

    private float currentRecoil;
    private Transform recoilTarget;

    private void Awake()
    {
        recoilTarget = target != null ? target : transform;
    }

    public void Recoil()
    {
        Recoil(recoilDistance);
    }

    public void Recoil(float recoilDistance)
    {
        if (!isActiveAndEnabled) return;

        float newRecoil = Mathf.Min(currentRecoil + Mathf.Max(0f, recoilDistance), Mathf.Max(0f, maxRecoil));
        ApplyRecoil(newRecoil);
    }

    private void Update()
    {
        float newRecoil = Mathf.MoveTowards(currentRecoil, 0f, Mathf.Max(0f, recoverySpeed) * Time.deltaTime);
        ApplyRecoil(newRecoil);
    }

    private void OnDisable()
    {
        ApplyRecoil(0f);
    }

    private void ApplyRecoil(float newRecoil)
    {
        if (recoilTarget != null)
        {
            // Apply only the change in offset, preserving other position adjustments.
            recoilTarget.localPosition += Vector3.forward * (currentRecoil - newRecoil);
        }

        currentRecoil = newRecoil;
=======
    [Min(0f)] public float kickDistance = 0.08f;
    [Min(0f)] public float returnSpeed = 14f;
    [Min(0f)] public float maxKickDistance = 0.16f;

    private Vector3 _initialLocalPosition;

    private void Awake()
    {
        _initialLocalPosition = transform.localPosition;
    }

    public void Fire()
    {
        Vector3 position = transform.localPosition;
        position.z = Mathf.Max(position.z - kickDistance,
            _initialLocalPosition.z - maxKickDistance);
        transform.localPosition = position;
    }

    private void LateUpdate()
    {
        transform.localPosition = Vector3.Lerp(transform.localPosition,
            _initialLocalPosition, returnSpeed * Time.deltaTime);
>>>>>>> 0c1684ff6366f11438946e978c2751edf65f06fa
    }
}
