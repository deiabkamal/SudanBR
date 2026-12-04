using UnityEngine;

// Prototype 1: third-person movement, touch joystick, look-drag, fire button and a simple HUD.
// Works with touch on Android and with WASD + mouse in the editor.
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public Transform cameraRig;
    public float moveSpeed = 4.5f;
    public float lookSpeed = 0.18f;
    public float gravity = -20f;

    CharacterController cc;
    Camera cam;
    float yaw, pitch = 10f, vy;
    int ammo = 30, reserve = 90;
    float health = 0.82f;
    int alive = 37;
    float zoneRadius = 120f;
    float fireCooldown;

    int joyFinger = -1, lookFinger = -1;
    Vector2 joyOrigin, joyPos, lastLook;
    Vector2 moveInput;

    Texture2D circleTex, whiteTex;
    GUIStyle label;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        cam = cameraRig.GetComponentInChildren<Camera>();
        yaw = transform.eulerAngles.y;
        Application.targetFrameRate = 60;
        circleTex = MakeCircle(128);
        whiteTex = Texture2D.whiteTexture;
    }

    void Update()
    {
        ReadInput();

        Vector3 fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
        Vector3 move = (fwd * moveInput.y + right * moveInput.x) * moveSpeed;
        vy = cc.isGrounded ? -1f : vy + gravity * Time.deltaTime;
        move.y = vy;
        cc.Move(move * Time.deltaTime);
        transform.rotation = Quaternion.Euler(0, yaw, 0);

        cameraRig.position = transform.position + Vector3.up * 1.6f;
        cameraRig.rotation = Quaternion.Euler(pitch, yaw, 0);

        fireCooldown -= Time.deltaTime;
        zoneRadius = Mathf.Max(20f, zoneRadius - Time.deltaTime * 0.8f);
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
                    if (InFireButton(t.position)) { Fire(); continue; }
                    if (t.position.x < Screen.width * 0.4f && joyFinger < 0) { joyFinger = t.fingerId; joyOrigin = t.position; }
                    else if (lookFinger < 0) { lookFinger = t.fingerId; lastLook = t.position; }
                }
                if (t.fingerId == joyFinger)
                {
                    joyPos = t.position;
                    Vector2 d = Vector2.ClampMagnitude(joyPos - joyOrigin, JoyRadius) / JoyRadius;
                    moveInput = d;
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) joyFinger = -1;
                }
                else if (t.fingerId == lookFinger)
                {
                    Vector2 delta = t.position - lastLook;
                    lastLook = t.position;
                    yaw += delta.x * lookSpeed;
                    pitch = Mathf.Clamp(pitch - delta.y * lookSpeed, -30f, 60f);
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) lookFinger = -1;
                }
            }
        }
        else
        {
            moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * 3f;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 3f, -30f, 60f);
            }
            if (Input.GetMouseButtonDown(0)) Fire();
        }
    }

    float JoyRadius => Screen.height * 0.12f;
    Vector2 FireCenter => new Vector2(Screen.width - Screen.height * 0.2f, Screen.height * 0.25f);
    float FireRadius => Screen.height * 0.11f;
    bool InFireButton(Vector2 p) => (p - FireCenter).magnitude < FireRadius;

    void Fire()
    {
        if (fireCooldown > 0f) return;
        if (ammo == 0)
        {
            int take = Mathf.Min(30, reserve);
            ammo = take; reserve -= take;
            fireCooldown = 1.2f;
            return;
        }
        ammo--;
        fireCooldown = 0.12f;
        Ray r = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        if (Physics.Raycast(r, out RaycastHit hit, 200f))
        {
            var target = hit.collider.GetComponent<Target>();
            if (target != null && target.Hit()) alive = Mathf.Max(1, alive - 1);
        }
    }

    void OnGUI()
    {
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            label.normal.textColor = Color.white;
        }
        float s = Screen.height;
        label.fontSize = Mathf.RoundToInt(s * 0.035f);

        // Crosshair
        DrawCircle(new Vector2(Screen.width / 2f, s / 2f), s * 0.008f, new Color(1, 1, 1, 0.9f));

        // Minimap (top-left)
        Rect mm = new Rect(s * 0.03f, s * 0.03f, s * 0.24f, s * 0.24f);
        GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(mm, whiteTex);
        GUI.color = new Color(0.27f, 0.55f, 0.65f, 0.9f);
        GUI.DrawTexture(new Rect(mm.x, mm.y + mm.height * 0.45f, mm.width, mm.height * 0.12f), whiteTex);
        float zr = mm.width * 0.5f * (zoneRadius / 120f);
        DrawCircleOutline(mm.center, zr);
        Vector2 me = mm.center + new Vector2(transform.position.x, -transform.position.z) / 240f * mm.width;
        DrawCircle(me, s * 0.012f, new Color(1f, 0.85f, 0.4f));

        // Compass + alive
        GUI.color = Color.white;
        string[] dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        string dir = dirs[Mathf.RoundToInt(Mathf.Repeat(yaw, 360f) / 45f) % 8];
        GUI.Label(new Rect(Screen.width / 2f - s * 0.3f, s * 0.02f, s * 0.6f, s * 0.06f), dir + "  " + Mathf.RoundToInt(Mathf.Repeat(yaw, 360f)), label);
        GUI.Label(new Rect(Screen.width - s * 0.32f, s * 0.02f, s * 0.3f, s * 0.06f), "ALIVE " + alive, label);

        // Health bar (bottom centre)
        Rect hb = new Rect(Screen.width / 2f - s * 0.3f, s * 0.92f, s * 0.6f, s * 0.025f);
        GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(hb, whiteTex);
        GUI.color = new Color(0.9f, 0.95f, 0.88f); GUI.DrawTexture(new Rect(hb.x, hb.y, hb.width * health, hb.height), whiteTex);

        // Ammo
        GUI.color = Color.white;
        GUI.Label(new Rect(Screen.width - s * 0.62f, s * 0.82f, s * 0.3f, s * 0.06f), ammo + " / " + reserve, label);

        // Joystick (bottom-left)
        Vector2 jc = joyFinger >= 0 ? ScreenToGui(joyOrigin) : new Vector2(s * 0.25f, s * 0.75f);
        DrawCircle(jc, JoyRadius, new Color(1, 1, 1, 0.18f));
        Vector2 knob = joyFinger >= 0 ? jc + new Vector2(moveInput.x, -moveInput.y) * JoyRadius : jc;
        DrawCircle(knob, JoyRadius * 0.45f, new Color(1, 1, 1, 0.5f));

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
        GUI.color = new Color(1, 1, 1, 0.8f);
        for (int i = 0; i < 32; i++)
        {
            float a = i / 32f * Mathf.PI * 2f;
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
