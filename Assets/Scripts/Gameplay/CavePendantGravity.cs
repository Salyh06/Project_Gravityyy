using UnityEngine;

public sealed class CavePendantGravity : MonoBehaviour
{
    [SerializeField] private HingeJoint2D[] pendants;
    private GravityManager gravity;

    private void Start()
    {
        gravity = GravityManager.Instance;
        if (!gravity) return;
        gravity.OnGravityChanged += OnGravityChanged;
        OnGravityChanged(gravity.CurrentGravityDirection);
    }

    private void OnDestroy()
    {
        if (gravity) gravity.OnGravityChanged -= OnGravityChanged;
    }

    private void OnGravityChanged(Vector2 direction)
    {
        for (int i = 0; i < pendants.Length; i++)
        {
            var joint = pendants[i];
            if (!joint || !joint.isActiveAndEnabled) continue;
            var body = joint.attachedRigidbody;
            body.WakeUp();

            // A perfectly inverted pendulum has zero torque until it tips.
            Vector2 offset = body.worldCenterOfMass - (Vector2)joint.transform.TransformPoint(joint.anchor);
            if (Vector2.Dot(offset.normalized, direction) < -0.98f && Mathf.Abs(body.angularVelocity) < 25f)
                body.angularVelocity = (i % 2 == 0 ? 1f : -1f) * (65f + 7f * (i % 5));
        }
    }
}