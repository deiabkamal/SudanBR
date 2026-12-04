using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runs one match: parachute drop, bots, loot, win / lose.
public class GameManager : MonoBehaviour
{
    public static GameManager I;
    public enum State { Drop, Playing, Won, Lost }

    public State state = State.Drop;
    public PlayerController playerController;
    public Health player;
    public GameObject botTemplate;
    public GameObject ammoTemplate, medkitTemplate, armorTemplate;
    public int botCount = 15;
    public int lootCount = 45;
    public Vector2 mapMin = new Vector2(-135f, -145f);
    public Vector2 mapMax = new Vector2(135f, 160f);

    public readonly List<Health> combatants = new List<Health>();
    public int finalRank;
    public string message = "";
    public float messageTime = -10f;

    static readonly Color[] outfits =
    {
        new Color(0.62f, 0.32f, 0.25f), new Color(0.25f, 0.4f, 0.6f), new Color(0.55f, 0.5f, 0.3f),
        new Color(0.35f, 0.5f, 0.35f), new Color(0.5f, 0.3f, 0.5f), new Color(0.75f, 0.6f, 0.35f)
    };

    void Awake() { I = this; }

    void Start()
    {
        combatants.Add(player);
        player.onDeath += OnPlayerDied;

        var mpb = new MaterialPropertyBlock();
        for (int i = 0; i < botCount; i++)
        {
            Vector3 p = RandomGroundPoint();
            var bot = Instantiate(botTemplate, p + Vector3.up * 1.1f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            bot.name = "Bot " + (i + 1);
            bot.SetActive(true);
            var r = bot.GetComponent<Renderer>();
            if (r != null)
            {
                Color c = outfits[i % outfits.Length];
                mpb.SetColor("_BaseColor", c);
                mpb.SetColor("_Color", c);
                r.SetPropertyBlock(mpb);
            }
            combatants.Add(bot.GetComponent<Health>());
        }

        for (int i = 0; i < lootCount; i++)
        {
            float roll = Random.value;
            GameObject t = roll < 0.5f ? ammoTemplate : roll < 0.8f ? medkitTemplate : armorTemplate;
            SpawnLoot(t, RandomGroundPoint());
        }
    }

    public Vector3 RandomGroundPoint()
    {
        for (int tries = 0; tries < 20; tries++)
        {
            Vector3 p = new Vector3(Random.Range(mapMin.x, mapMax.x), 80f, Random.Range(mapMin.y, mapMax.y));
            if (p.z > 38f && p.z < 102f && Mathf.Abs(p.x) > 6f) continue; // skip the river, except the bridge
            if (Physics.Raycast(p, Vector3.down, out RaycastHit hit, 120f) && hit.point.y > -0.5f)
                return hit.point;
        }
        return new Vector3(Random.Range(-20f, 20f), 0f, Random.Range(-20f, 20f));
    }

    void SpawnLoot(GameObject template, Vector3 groundPoint)
    {
        if (template == null) return;
        var go = Instantiate(template, groundPoint + Vector3.up * 0.5f, Quaternion.identity);
        go.SetActive(true);
    }

    public int AliveCount()
    {
        int n = 0;
        foreach (var h in combatants) if (!h.Dead) n++;
        return n;
    }

    public void Notify(string text)
    {
        message = text;
        messageTime = Time.time;
    }

    public void OnCombatantDied(Health h, Vector3 where)
    {
        // Dropped loot
        SpawnLoot(ammoTemplate, where + Vector3.right * 0.8f);
        if (Random.value < 0.5f) SpawnLoot(medkitTemplate, where + Vector3.left * 0.8f);

        if (Time.time - h.lastHitTime < 0.2f && state == State.Playing)
            Notify(h.name + " eliminated  |  " + (AliveCount()) + " left");

        if (state == State.Playing && !player.Dead && AliveCount() == 1)
        {
            state = State.Won;
            finalRank = 1;
        }
    }

    void OnPlayerDied(Health h)
    {
        finalRank = AliveCount() + 1;
        state = State.Lost;
    }

    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
