using UnityEngine;

public class SmoothFollowCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Range(1f, 20f)] private float positionSmoothing = 8f;
    [SerializeField, Range(1f, 20f)] private float rotationSmoothing = 4f;
    [SerializeField] private bool lockRoll = true;

    [Header("Framing")]
    [Tooltip("Positive values tilt the camera down, in degrees")]
    [SerializeField, Range(-30f, 30f)] private float pitchOffset = 8f;
    [Tooltip("Offset relative to head direction: X right, Y up, Z forward (meters)")]
    [SerializeField] private Vector3 positionOffset = Vector3.zero;

    private void Start()
    {
        if (target == null) return;
        transform.SetPositionAndRotation(GetTargetPosition(), GetTargetRotation());
    }

    private void LateUpdate()
    {
        if (target == null) return;

        float dt = Time.deltaTime;
        float posT = 1f - Mathf.Exp(-positionSmoothing * dt);
        float rotT = 1f - Mathf.Exp(-rotationSmoothing * dt);

        transform.position = Vector3.Lerp(transform.position, GetTargetPosition(), posT);
        transform.rotation = Quaternion.Slerp(transform.rotation, GetTargetRotation(), rotT);
    }

    private Vector3 GetTargetPosition()
    {
        Quaternion yaw = Quaternion.Euler(0f, target.eulerAngles.y, 0f);
        return target.position + yaw * positionOffset;
    }

    private Quaternion GetTargetRotation()
    {
        if (!lockRoll) return target.rotation * Quaternion.Euler(pitchOffset, 0f, 0f);
        Vector3 e = target.rotation.eulerAngles;
        return Quaternion.Euler(e.x + pitchOffset, e.y, 0f);
    }
}
