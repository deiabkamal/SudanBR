using UnityEngine;

// A pickup on the ground: ammo, medkit or armour. Picked up when the player walks over it.
public class Loot : MonoBehaviour
{
    public enum Kind { Ammo, Medkit, Armor }
    public Kind kind;

    void Update()
    {
        transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
        var gm = GameManager.I;
        if (gm == null || gm.playerController == null) return;
        Vector3 d = gm.playerController.transform.position - transform.position;
        d.y *= 0.5f;
        if (d.magnitude < 1.8f && gm.playerController.Pickup(this)) Destroy(gameObject);
    }
}
