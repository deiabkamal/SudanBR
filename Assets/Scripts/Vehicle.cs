using UnityEngine;

// A drivable vehicle (rickshaw). Kinematic: follows the ground, stops at walls and houses.
public class Vehicle : MonoBehaviour
{
    public float maxSpeed = 14f;
    public float reverseSpeed = 5f;
    public float accel = 9f;
    public float turnRate = 75f;
    public float forwardSign = 1f; // flip to -1 if the model faces backwards
    public float halfWidth = 0.75f, halfLength = 1.3f;

    public bool occupied;
    public float Speed => speed;

    float speed, groundOffset;
    Collider[] own;

    Vector3 Forward => transform.forward * forwardSign;

    void Start()
    {
        own = GetComponentsInChildren<Collider>();
        groundOffset = transform.position.y - GroundY(transform.position);
    }

    bool IsOwn(Collider c)
    {
        foreach (var o in own) if (o == c) return true;
        return false;
    }

    float GroundY(Vector3 p)
    {
        float best = float.NegativeInfinity;
        foreach (var hit in Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (IsOwn(hit.collider) || hit.collider is CharacterController) continue;
            if (hit.point.y > best) best = hit.point.y;
        }
        return float.IsNegativeInfinity(best) ? p.y - groundOffset : best;
    }

    bool Blocked(Vector3 next)
    {
        var hits = Physics.OverlapBox(next + Vector3.up * 0.2f, new Vector3(halfWidth, 0.6f, halfLength), transform.rotation, ~0, QueryTriggerInteraction.Ignore);
        foreach (var c in hits)
        {
            if (IsOwn(c)) continue;
            if (c.GetComponent<PlayerController>() != null) continue;
            return true;
        }
        return false;
    }

    public void Drive(Vector2 input, float dt)
    {
        float target = input.y >= 0f ? input.y * maxSpeed : input.y * reverseSpeed;
        speed = Mathf.MoveTowards(speed, target, accel * dt);
        if (Mathf.Abs(speed) > 0.3f)
            transform.Rotate(0f, input.x * turnRate * dt * Mathf.Sign(speed), 0f);

        Vector3 next = transform.position + Forward * speed * dt;
        if (Blocked(next)) { speed = 0f; return; }
        float gy = GroundY(next);
        if (gy < -0.9f) { speed = 0f; return; } // do not drive into the Nile
        next.y = gy + groundOffset;
        transform.position = next;
    }

    public void Stop() { speed = 0f; }
}
