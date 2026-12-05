using UnityEngine;

<<<<<<< HEAD
public class CameraRecoil : MonoBehaviour
{
    [Tooltip("Object to rotate in its local space. Leave unassigned to use this object.")]
    public Transform target;

    [Min(0f)]
    [Tooltip("Upward rotation in degrees added by each recoil.")]
    public float recoilAngle = 2f;

    [Min(0f)]
    [Tooltip("Recovery speed in degrees per second.")]
    public float recoverySpeed = 10f;

    [Min(0f)]
    [Tooltip("Maximum accumulated recoil in degrees.")]
    public float maxRecoil = 10f;

    private float currentRecoil;
    private Transform recoilTarget;

    private void Awake()
    {
        recoilTarget = target != null ? target : transform;
    }

    // Call this when the weapon fires to apply the configured recoil.
    public void Recoil()
    {
        Recoil(recoilAngle);
    }

    // The overload allows individual shots to specify a different recoil angle.
    public void Recoil(float recoilAngle)
    {
        if (!isActiveAndEnabled) return;

        float newRecoil = Mathf.Min(currentRecoil + Mathf.Max(0f, recoilAngle), Mathf.Max(0f, maxRecoil));
        ApplyRecoil(newRecoil);
    }

    // Allows a rotation controller to preserve recoil when it writes the target's rotation.
    public float GetRecoilOffset(Transform controlledTarget)
    {
        return recoilTarget == controlledTarget ? currentRecoil : 0f;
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
            // Negative local X pitches the object's forward direction upward in Unity.
            recoilTarget.Rotate(Vector3.right, currentRecoil - newRecoil, Space.Self);
        }

        currentRecoil = newRecoil;
    }
}
=======
// Update the recoil pivot before Cinemachine samples its follow target.
[DefaultExecutionOrder(-100)]
public class CameraRecoil : MonoBehaviour
{
    [Min(0f)] public float kickAngle = 2f;
    [Min(0f)] public float recoverySpeed = 10f;
    [Min(0f)] public float maxKick = 8f;

    private float _recoil;

    public void Fire()
    {
        _recoil = Mathf.Clamp(_recoil + kickAngle, 0f, maxKick);
    }

    private void LateUpdate()
    {
        // Negative local X pitches the camera upwards. Apply the full kick first.
        transform.localRotation = Quaternion.Euler(-_recoil, 0f, 0f);
        _recoil = Mathf.MoveTowards(_recoil, 0f, recoverySpeed * Time.deltaTime);
    }
}
>>>>>>> 0c1684ff6366f11438946e978c2751edf65f06fa
