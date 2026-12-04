using UnityEngine;

// Practice dummy: falls over after three hits, then stands up again.
public class Target : MonoBehaviour
{
    int hits;
    bool down;
    float downTimer;

    public bool Hit()
    {
        if (down) return false;
        hits++;
        if (hits < 3) return false;
        down = true;
        downTimer = 4f;
        transform.rotation = Quaternion.Euler(80f, transform.eulerAngles.y, 0f);
        return true;
    }

    void Update()
    {
        if (!down) return;
        downTimer -= Time.deltaTime;
        if (downTimer <= 0f)
        {
            down = false;
            hits = 0;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        }
    }
}
