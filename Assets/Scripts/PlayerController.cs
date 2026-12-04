using UnityEngine;

// Player: parachute drop, third-person movement, touch joystick, look-drag, fire, loot and the HUD.
// Works with touch on Android and with WASD + mouse in the editor.
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Health))]
public class PlayerController : MonoBehaviour
{
    public Transform cameraRig;
    public float moveSpeed = 4.5f;
    public float dropSpeed = 9f;
    public float fallSpeed = 7f;
    public float lookSpeed = 0.18f;
    public float gravity = -20f;
    public float shotDamage = 22f;

    CharacterController cc;
    Health health;
    Camera cam;
    float yaw, pitch = 35f, vy;
    int ammo = 30, reserve = 30, kills;
    float fireCooldown, muzzleTime = -10f, pickupTime = -10f;
    string pickupText = "";

    int joyFinger = -1, lookFinger = -1;
    Vector2 joyOrigin, lastLook;
    Vector2 moveInput;

    Vehicle vehicle, nearVehicle;
    Vehicle[] vehicles;
    Transform camT;
    Renderer[] myRenderers;

    Texture2D circleTex, whiteTex;
    GUIStyle label, big, button;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        health = GetComponent<Health>();
        cam = cameraRig.GetComponentInChildren<Camera>();
        yaw = transform.eulerAngles.y;
        Application.targetFrameRate = 60;
        camT = cam.transform;
        vehicles = FindObjectsByType<Vehicle>(FindObjectsSortMode.None);
        myRenderers = GetComponentsInChildren<Renderer>();
        circleTex = MakeCircle(128);
        whiteTex = Texture2D.whiteTexture;
    }

    GameManager.State State => GameManager.I != null ? GameManager.I.state : GameManager.State.Playing;

    void Update()
    {
        bool over = State == GameManager.State.Won || State == GameManager.State.Lost;
        if (!over) ReadInput(); else moveInput = Vector2.zero;

        Vector3 fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0, yaw, 0) * Vector3.right;

        if (vehicle != null)
        {
            if (health.Dead || over) ExitVehicle();
            else
            {
                vehicle.Drive(moveInput, Time.deltaTime);
                transform.position = vehicle.transform.position + Vector3.up * 0.2f;
                yaw = Mathf.LerpAngle(yaw, vehicle.transform.eulerAngles.y + (vehicle.forwardSign < 0 ? 180f : 0f), 4f * Time.deltaTime);
            }
        }
        else if (!health.Dead)
        {
            if (State == GameManager.State.Drop)
            {
                Vector3 move = (fwd * moveInput.y + right * moveInput.x) * dropSpeed;
                move.y = -fallSpeed;
                cc.Move(move * Time.deltaTime);
                if (cc.isGrounded && GameManager.I != null)
                {
                    GameManager.I.state = GameManager.State.Playing;
                    pitch = 10f;
                }
            }
            else
            {
                Vector3 move = (fwd * moveInput.y + right * moveInput.x) * moveSpeed;
                vy = cc.isGrounded ? -1f : vy + gravity * Time.deltaTime;
                move.y = vy;
                cc.Move(move * Time.deltaTime);
            }
            transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        nearVehicle = null;
        if (vehicle == null && State == GameManager.State.Playing && !health.Dead)
            foreach (var v in vehicles)
                if (!v.occupied && (v.transform.position - transform.position).magnitude < 3.5f) { nearVehicle = v; break; }

        camT.localPosition = Vector3.Lerp(camT.localPosition, vehicle != null ? new Vector3(0f, 1.2f, -7.5f) : new Vector3(0.7f, 0.35f, -4f), 5f * Time.deltaTime);
        cameraRig.position = transform.position + Vector3.up * 1.6f;
        cameraRig.rotation = Quaternion.Euler(pitch, yaw, 0);
        fireCooldown -= Time.deltaTime;
    }

    void ReadInput()
    {
        moveInput = Vector2.zero;
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began)
                {
                    if (InActionButton(t.position)) { OnAction(); continue; }
                    if (InFireButton(t.position)) { Fire(); continue; }
                    if (t.position.x < Screen.width * 0.4f && joyFinger < 0) { joyFinger = t.fingerId; joyOrigin = t.position; }
                    else if (lookFinger < 0) { lookFinger = t.fingerId; lastLook = t.position; }
                }
                if (t.fingerId == joyFinger)
                {
                    moveInput = Vector2.ClampMagnitude(t.position - joyOrigin, JoyRadius) / JoyRadius;
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { joyFinger = -1; moveInput = Vector2.zero; }
                }
                else if (t.fingerId == lookFinger)
                {
                    Vector2 delta = t.position - lastLook;
                    lastLook = t.position;
                    yaw += delta.x * lookSpeed;
                    pitch = Mathf.Clamp(pitch - delta.y * lookSpeed, -30f, 70f);
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) lookFinger = -1;
                }
            }
        }
        else
        {
            joyFinger = -1; lookFinger = -1;
            moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * 3f;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 3f, -30f, 70f);
            }
            if (Input.GetKeyDown(KeyCode.F)) OnAction();
            else if (Input.GetMouseButtonDown(0)) Fire();
        }
    }

    float JoyRadius => Screen.height * 0.12f;
    Vector2 FireCenter => new Vector2(Screen.width - Screen.height * 0.2f, Screen.height * 0.25f);
    float FireRadius => Screen.height * 0.11f;
    bool InFireButton(Vector2 p) => (p - FireCenter).magnitude < FireRadius;

    void EnterVehicle(Vehicle v)
    {
        vehicle = v;
        v.occupied = true;
        cc.enabled = false;
        foreach (var r in myRenderers) r.enabled = false;
    }

    void ExitVehicle()
    {
        if (vehicle == null) return;
        Vector3 side = vehicle.transform.position + vehicle.transform.right * 2.2f;
        vehicle.Stop();
        vehicle.occupied = false;
        vehicle = null;
        transform.position = side + Vector3.up * 1.2f;
        cc.enabled = true;
        foreach (var r in myRenderers) r.enabled = true;
    }

    float ActionRadius => Screen.height * 0.08f;
    Vector2 ActionCenter => new Vector2(Screen.width - Screen.height * 0.2f, Screen.height * 0.52f);
    bool InActionButton(Vector2 p) => (vehicle != null || nearVehicle != null) && (p - ActionCenter).magnitude < ActionRadius;

    void OnAction()
    {
        if (vehicle != null) ExitVehicle();
        else if (nearVehicle != null) EnterVehicle(nearVehicle);
    }

    void Fire()
    {
        if (vehicle != null) return;
        if (State != GameManager.State.Playing || health.Dead || fireCooldown > 0f) return;
        if (ammo == 0)
        {
            if (reserve == 0) { ShowPickup("No ammo - find ammo boxes"); return; }
            int take = Mathf.Min(30, reserve);
            ammo = take; reserve -= take;
            fireCooldown = 1.2f;
            ShowPickup("Reloading...");
            return;
        }
        ammo--;
        fireCooldown = 0.12f;
        muzzleTime = Time.time;
        Ray r = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        r.origin += r.direction * 4.5f; // start past the player's own body
        if (Physics.Raycast(r, out RaycastHit hit, 250f))
        {
            var h = hit.collider.GetComponentInParent<Health>();
            if (h != null && h != health && !h.Dead)
            {
                h.Damage(shotDamage);
                if (h.Dead) kills++;
            }
        }
    }

    public bool Pickup(Loot loot)
    {
        if (health.Dead) return false;
        switch (loot.kind)
        {
            case Loot.Kind.Ammo:
                reserve += 30; ShowPickup("+30 ammo"); return true;
            case Loot.Kind.Medkit:
                if (health.hp >= health.max) return false;
                health.Heal(50f); ShowPickup("+50 health"); return true;
            case Loot.Kind.Armor:
                if (health.armor >= 100f) return false;
                health.armor = 100f; ShowPickup("Armour equipped"); return true;
        }
        return false;
    }

    void ShowPickup(string text) { pickupText = text; pickupTime = Time.time; }

    void OnGUI()
    {
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            label.normal.textColor = Color.white;
            big = new GUIStyle(label);
            button = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
        }
        float s = Screen.height;
        label.fontSize = Mathf.RoundToInt(s * 0.035f);
        big.fontSize = Mathf.RoundToInt(s * 0.08f);
        button.fontSize = Mathf.RoundToInt(s * 0.045f);
        var gm = GameManager.I;
        var zone = Zone.I;

        // Damage flash
        float hitAge = Time.time - health.lastHitTime;
        if (hitAge < 0.3f)
        {
            GUI.color = new Color(0.8f, 0f, 0f, 0.35f * (1f - hitAge / 0.3f));
            GUI.DrawTexture(new Rect(0, 0, Screen.width, s), whiteTex);
        }
        // Outside-zone tint
        if (zone != null && zone.Outside(transform.position) && State == GameManager.State.Playing)
        {
            GUI.color = new Color(0.2f, 0.4f, 1f, 0.15f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, s), whiteTex);
        }
        GUI.color = Color.white;

        // End screen
        if (State == GameManager.State.Won || State == GameManager.State.Lost)
        {
            GUI.color = new Color(0, 0, 0, 0.55f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, s), whiteTex);
            GUI.color = Color.white;
            string title = State == GameManager.State.Won ? "#1  YOU WIN!" : "ELIMINATED";
            GUI.Label(new Rect(0, s * 0.25f, Screen.width, s * 0.12f), title, big);
            GUI.Label(new Rect(0, s * 0.4f, Screen.width, s * 0.06f), "Rank #" + (gm != null ? gm.finalRank : 0) + "    Kills: " + kills, label);
            if (GUI.Button(new Rect(Screen.width / 2f - s * 0.3f, s * 0.6f, s * 0.6f, s * 0.12f), "PLAY AGAIN", button) && gm != null)
                gm.Restart();
            return;
        }

        // Crosshair + muzzle flash
        Vector2 mid = new Vector2(Screen.width / 2f, s / 2f);
        DrawCircle(mid, s * 0.008f, new Color(1, 1, 1, 0.9f));
        if (Time.time - muzzleTime < 0.05f) DrawCircle(mid + new Vector2(s * 0.05f, s * 0.04f), s * 0.03f, new Color(1f, 0.85f, 0.4f, 0.8f));

        // Minimap (top-left): river, zone, me
        Rect mm = new Rect(s * 0.03f, s * 0.03f, s * 0.26f, s * 0.26f);
        GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(mm, whiteTex);
        float mapSize = 320f;
        Vector2 ToMap(Vector3 w) => mm.center + new Vector2(w.x, -(w.z - 10f)) / mapSize * mm.width;
        Vector2 r0 = ToMap(new Vector3(-160, 0, 100)), r1 = ToMap(new Vector3(160, 0, 40));
        GUI.color = new Color(0.27f, 0.55f, 0.65f, 0.9f);
        GUI.DrawTexture(new Rect(mm.x, r0.y, mm.width, r1.y - r0.y), whiteTex);
        if (zone != null) DrawCircleOutline(ToMap(zone.center), zone.radius / mapSize * mm.width);
        DrawCircle(ToMap(transform.position), s * 0.012f, new Color(1f, 0.85f, 0.4f));

        // Compass, alive, zone status
        GUI.color = Color.white;
        string[] dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        float heading = Mathf.Repeat(yaw, 360f);
        GUI.Label(new Rect(mid.x - s * 0.3f, s * 0.02f, s * 0.6f, s * 0.06f), dirs[Mathf.RoundToInt(heading / 45f) % 8] + "  " + Mathf.RoundToInt(heading), label);
        GUI.Label(new Rect(Screen.width - s * 0.34f, s * 0.02f, s * 0.32f, s * 0.06f), "ALIVE " + (gm != null ? gm.AliveCount() : 1) + "   KILLS " + kills, label);
        if (zone != null) GUI.Label(new Rect(mid.x - s * 0.4f, s * 0.08f, s * 0.8f, s * 0.05f), zone.status, label);

        if (State == GameManager.State.Drop)
            GUI.Label(new Rect(0, s * 0.18f, Screen.width, s * 0.06f), "PARACHUTING - steer with the joystick", label);

        // Messages
        if (gm != null && Time.time - gm.messageTime < 2.5f)
            GUI.Label(new Rect(0, s * 0.62f, Screen.width, s * 0.05f), gm.message, label);
        if (Time.time - pickupTime < 1.5f)
            GUI.Label(new Rect(0, s * 0.68f, Screen.width, s * 0.05f), pickupText, label);

        // Health + armour (bottom centre)
        Rect hb = new Rect(mid.x - s * 0.3f, s * 0.92f, s * 0.6f, s * 0.025f);
        GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(hb, whiteTex);
        float hpk = health.hp / health.max;
        GUI.color = hpk > 0.3f ? new Color(0.9f, 0.95f, 0.88f) : new Color(0.95f, 0.3f, 0.25f);
        GUI.DrawTexture(new Rect(hb.x, hb.y, hb.width * hpk, hb.height), whiteTex);
        if (health.armor > 0f)
        {
            GUI.color = new Color(0.35f, 0.6f, 1f, 0.9f);
            GUI.DrawTexture(new Rect(hb.x, hb.y - s * 0.015f, hb.width * health.armor / 100f, s * 0.01f), whiteTex);
        }

        // Ammo
        GUI.color = Color.white;
        GUI.Label(new Rect(Screen.width - s * 0.62f, s * 0.82f, s * 0.3f, s * 0.06f), ammo + " / " + reserve, label);

        // Joystick (bottom-left)
        Vector2 jc = joyFinger >= 0 ? ScreenToGui(joyOrigin) : new Vector2(s * 0.25f, s * 0.75f);
        DrawCircle(jc, JoyRadius, new Color(1, 1, 1, 0.18f));
        Vector2 knob = joyFinger >= 0 ? jc + new Vector2(moveInput.x, -moveInput.y) * JoyRadius : jc;
        DrawCircle(knob, JoyRadius * 0.45f, new Color(1, 1, 1, 0.5f));

        // Drive / exit button
        if (vehicle != null || nearVehicle != null)
        {
            Vector2 ac = ScreenToGui(ActionCenter);
            DrawCircle(ac, ActionRadius, new Color(1f, 0.82f, 0.2f, 0.45f));
            GUI.color = Color.white;
            GUI.Label(new Rect(ac.x - ActionRadius, ac.y - ActionRadius, ActionRadius * 2, ActionRadius * 2), vehicle != null ? "EXIT" : "DRIVE", label);
        }
        if (vehicle != null)
            GUI.Label(new Rect(mid.x - s * 0.3f, s * 0.84f, s * 0.6f, s * 0.05f), Mathf.RoundToInt(Mathf.Abs(vehicle.Speed) * 3.6f) + " km/h", label);

        // Fire button
        Vector2 fc = ScreenToGui(FireCenter);
        DrawCircle(fc, FireRadius, new Color(1, 1, 1, 0.28f));
        GUI.color = Color.white;
        GUI.Label(new Rect(fc.x - FireRadius, fc.y - FireRadius, FireRadius * 2, FireRadius * 2), "FIRE", label);
    }

    Vector2 ScreenToGui(Vector2 p) => new Vector2(p.x, Screen.height - p.y);

    void DrawCircle(Vector2 c, float r, Color col)
    {
        GUI.color = col;
        GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2, r * 2), circleTex);
        GUI.color = Color.white;
    }

    void DrawCircleOutline(Vector2 c, float r)
    {
        GUI.color = new Color(1, 1, 1, 0.85f);
        for (int i = 0; i < 40; i++)
        {
            float a = i / 40f * Mathf.PI * 2f;
            Vector2 p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            GUI.DrawTexture(new Rect(p.x - 1.5f, p.y - 1.5f, 3, 3), whiteTex);
        }
        GUI.color = Color.white;
    }

    static Texture2D MakeCircle(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d)));
            }
        tex.Apply();
        return tex;
    }
}
