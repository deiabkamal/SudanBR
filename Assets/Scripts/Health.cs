using UnityEngine;

// Health and armour for the player and the bots.
public class Health : MonoBehaviour
{
    public float max = 100f;
    public float hp = 100f;
    public float armor = 0f;
    public float lastHitTime = -10f;
    public System.Action<Health> onDeath;

    public bool Dead => hp <= 0f;

    public void Damage(float amount)
    {
        if (Dead) return;
        if (armor > 0f)
        {
            float absorbed = Mathf.Min(armor, amount * 0.5f);
            armor -= absorbed;
            amount -= absorbed;
        }
        hp -= amount;
        lastHitTime = Time.time;
        if (hp <= 0f)
        {
            hp = 0f;
            onDeath?.Invoke(this);
        }
    }

    public void Heal(float amount)
    {
        if (!Dead) hp = Mathf.Min(max, hp + amount);
    }
}
