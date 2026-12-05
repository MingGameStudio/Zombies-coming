using UnityEngine;

public class GunRecoil : MonoBehaviour
{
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

    }
}
