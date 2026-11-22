using UnityEngine;

public class GunRecoil : MonoBehaviour
{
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
    }
}
