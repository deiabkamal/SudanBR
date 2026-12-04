using UnityEngine;

// Simple AI opponent: wanders inside the safe zone, fights the nearest visible combatant.
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Health))]
public class Bot : MonoBehaviour
{
    public float speed = 3.2f;
    public float range = 40f;
    public float accuracy = 0.3f;
    public float damage = 9f;

    CharacterController cc;
    Health hp;
    Vector3 wanderTarget;
    float vy, shootTimer, repath, scanTimer;
    Health target;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        hp = GetComponent<Health>();
        hp.onDeath += OnDeath;
        shootTimer = Random.Range(0.5f, 1.5f);
        NewWander();
    }

    void NewWander()
    {
        var z = Zone.I;
        Vector3 c = z != null ? z.center : transform.position;
        float r = z != null ? z.radius * 0.6f : 40f;
        Vector2 p = Random.insideUnitCircle * r;
        wanderTarget = c + new Vector3(p.x, 0f, p.y);
        repath = Random.Range(5f, 10f);
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    void Update()
    {
        if (hp.Dead) return;
        var gm = GameManager.I;
        if (gm == null || gm.state == GameManager.State.Won || gm.state == GameManager.State.Lost) return;

        repath -= Time.deltaTime;
        if (repath <= 0f || Flat(wanderTarget - transform.position).magnitude < 2f) NewWander();
        if (Zone.I != null && Zone.I.Outside(wanderTarget)) NewWander();

        scanTimer -= Time.deltaTime;
        if (scanTimer <= 0f) { scanTimer = 0.3f; target = FindTarget(gm); }
        if (target != null && target.Dead) target = null;

        Vector3 move = Vector3.zero;
        if (target != null)
        {
            Vector3 to = Flat(target.transform.position - transform.position);
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
            if (to.magnitude > 15f) move = to.normalized * speed;
            shootTimer -= Time.deltaTime;
            if (shootTimer <= 0f)
            {
                shootTimer = Random.Range(0.4f, 0.9f);
                if (Random.value < accuracy) target.Damage(damage);
            }
        }
        else
        {
            Vector3 to = Flat(wanderTarget - transform.position);
            if (to.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(to);
                move = to.normalized * speed;
            }
        }

        vy = cc.isGrounded ? -1f : vy - 20f * Time.deltaTime;
        move.y = vy;
        cc.Move(move * Time.deltaTime);
    }

    Health FindTarget(GameManager gm)
    {
        Health best = null;
        float bestD = range;
        foreach (var h in gm.combatants)
        {
            if (h == hp || h.Dead) continue;
            float d = Vector3.Distance(h.transform.position, transform.position);
            if (d < bestD && LineOfSight(h)) { bestD = d; best = h; }
        }
        return best;
    }

    bool LineOfSight(Health h)
    {
        Vector3 a = transform.position + Vector3.up * 0.6f;
        Vector3 b = h.transform.position + Vector3.up * 0.6f;
        if (Physics.Linecast(a, b, out RaycastHit hit)) return hit.collider.GetComponentInParent<Health>() == h;
        return true;
    }

    void OnDeath(Health h)
    {
        cc.enabled = false;
        transform.rotation = Quaternion.Euler(85f, transform.eulerAngles.y, 0f);
        transform.position += Vector3.down * 0.6f;
        if (GameManager.I != null) GameManager.I.OnCombatantDied(h, transform.position);
    }
}
