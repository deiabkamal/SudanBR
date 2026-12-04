using UnityEngine;

// The blue safe zone: waits, then shrinks towards a new centre, phase after phase.
// Anyone outside loses health every second.
public class Zone : MonoBehaviour
{
    public static Zone I;

    public Vector3 center;
    public float radius = 150f;
    public float dps = 1f;
    public string status = "";

    readonly float[] radii = { 150f, 90f, 50f, 25f, 8f };
    readonly float[] waits = { 40f, 30f, 25f, 20f, 15f };
    readonly float[] shrinks = { 30f, 25f, 20f, 15f, 15f };
    readonly float[] damage = { 1f, 2f, 4f, 6f, 10f };

    int phase;
    float t, tick;
    bool shrinking;
    Vector3 startC, targetC;
    float startR, targetR;

    void Awake() { I = this; }

    void Start()
    {
        center = new Vector3(transform.position.x, 0f, transform.position.z);
        radius = radii[0];
        PickNext();
        Apply();
    }

    void PickNext()
    {
        startC = center;
        startR = radius;
        if (phase + 1 < radii.Length)
        {
            targetR = radii[phase + 1];
            Vector2 r = Random.insideUnitCircle * (startR - targetR) * 0.6f;
            targetC = startC + new Vector3(r.x, 0f, r.y);
        }
        else
        {
            targetR = radius;
            targetC = center;
        }
        t = 0f;
        shrinking = false;
    }

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null || gm.state == GameManager.State.Won || gm.state == GameManager.State.Lost) return;

        t += Time.deltaTime;
        if (phase < radii.Length - 1)
        {
            if (!shrinking)
            {
                status = "Zone shrinks in " + Mathf.CeilToInt(waits[phase] - t) + "s";
                if (t >= waits[phase]) { shrinking = true; t = 0f; }
            }
            else
            {
                float k = Mathf.Clamp01(t / shrinks[phase]);
                radius = Mathf.Lerp(startR, targetR, k);
                center = Vector3.Lerp(startC, targetC, k);
                status = "Zone shrinking!";
                if (k >= 1f) { phase++; PickNext(); }
            }
        }
        else status = "Final zone";

        dps = damage[Mathf.Min(phase, damage.Length - 1)];
        Apply();

        tick += Time.deltaTime;
        if (tick >= 1f)
        {
            tick = 0f;
            foreach (var h in gm.combatants)
                if (!h.Dead && Outside(h.transform.position)) h.Damage(dps);
        }
    }

    void Apply()
    {
        transform.position = new Vector3(center.x, 0f, center.z);
        transform.localScale = new Vector3(radius * 2f, 40f, radius * 2f);
    }

    public bool Outside(Vector3 p)
    {
        Vector3 d = p - center;
        d.y = 0f;
        return d.magnitude > radius;
    }
}
