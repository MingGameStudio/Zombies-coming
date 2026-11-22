using UnityEngine;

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
