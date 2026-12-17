using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ChristmasRoom : MonoBehaviour
{
    [Header("Drag your sounds here (all optional)")]
    public AudioClip music;
    public AudioClip fireLoop, addWood, lightsOn, lightsOff, sip, refill, catPurr, windowLoop, radioClick;

    [Header("Picture and fire volume")]
    public Texture2D picture;
    [Range(0, 1)] public float fireVolume = 1;

    class Puff { public SpriteRenderer sr; public Vector3 vel; public float age, life, size; public Color color; }

    readonly List<Puff> puffs = new List<Puff>();
    readonly Dictionary<Collider, (string label, Action act)> hotspots = new Dictionary<Collider, (string label, Action act)>();
    readonly List<GameObject> logs = new List<GameObject>();
    readonly List<(Material mat, Color color)> bulbs = new List<(Material mat, Color color)>();
    readonly List<Transform> tail = new List<Transform>();

    Camera cam;
    Material baseMat;
    Sprite dot, heart;
    Light fireLight, treeLight;
    AudioSource fireAudio, woodAudio, catAudio, radioAudio, radioSwitch, windowAudio, lightsOnAudio, lightsOffAudio, sipAudio, refillAudio;
    Material radioDial;
    Transform mug, catBody;
    GameObject tea, eyesOpen, eyesShut;
    float fuel = 0.6f, awake, yaw, pitch = 8, dragDistance, flameTimer, steamTimer, snowTimer, heartTimer;
    Vector2 lastMouse;
    bool treeOn = true, radioOn = true, drinking;
    int sips = 3;
    string hover = "";

    static readonly Vector3 catPos = new Vector3(-0.8f, 0.02f, 2.2f);
    static readonly Color wood = new Color(0.35f, 0.2f, 0.1f), brick = new Color(0.55f, 0.2f, 0.15f),
        red = new Color(0.7f, 0.07f, 0.07f), gold = new Color(1f, 0.75f, 0.2f), dark = new Color(0.06f, 0.04f, 0.03f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    void Start()
    {
        var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseMat = temp.GetComponent<Renderer>().sharedMaterial;
        Destroy(temp);
        dot = MakeSprite((x, y) => Mathf.Clamp01(1 - Mathf.Sqrt(x * x + y * y)));
        heart = MakeSprite((x, y) => { x *= 1.3f; y *= 1.3f; float a = x * x + y * y - 1; return a * a * a - x * x * y * y * y <= 0 ? 1 : 0; });

        cam = Camera.main;
        if (!cam) { cam = new GameObject("Camera").AddComponent<Camera>(); cam.gameObject.AddComponent<AudioListener>(); }
        cam.transform.position = V(0, 1.6f, -1.5f);
        cam.nearClipPlane = 0.05f;
        var sun = GameObject.Find("Directional Light");
        if (sun) sun.GetComponent<Light>().intensity = 0.15f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.35f, 0.3f, 0.3f);
        RenderSettings.reflectionIntensity = 0;

        BuildRoom();
        BuildFireplace();
        BuildTree();
        BuildMug();
        BuildCat();

        BuildRadio();

        BuildPicture();
        CreateSpeakers();
        Loop(radioAudio, music);
        Loop(windowAudio, windowLoop);
        Loop(fireAudio, fireLoop);
    }

    // ---------- Scene ----------
    void BuildRoom()
    {
        var wall = new Color(0.55f, 0.65f, 0.55f);
        Box(V(0, -0.1f, 0), V(8, 0.2f, 8), new Color(0.45f, 0.28f, 0.15f));
        Box(V(0, 3.3f, 0), V(8, 0.2f, 8), new Color(0.85f, 0.8f, 0.7f));
        Box(V(0, 1.6f, 4.1f), V(8, 3.2f, 0.2f), wall);
        Box(V(0, 1.6f, -4.1f), V(8, 3.2f, 0.2f), wall);
        Box(V(-4.1f, 1.6f, 0), V(0.2f, 3.2f, 8), wall);
        Box(V(4.1f, 1.6f, 0), V(0.2f, 3.2f, 8), wall);
        Box(V(-0.5f, 0.01f, 2.2f), V(2.4f, 0.02f, 1.5f), new Color(0.5f, 0.1f, 0.12f)); // rug
        Box(V(2, 1.1f, -3.98f), V(1.1f, 2.2f, 0.05f), wood); // door
        Lamp(V(0, 2.7f, 0), new Color(1, 0.85f, 0.7f), 8, 0.8f);

        // Window with a snowy night (left wall)
        var pane = Box(V(-3.98f, 1.7f, 1.5f), V(0.03f, 1.2f, 1.5f), new Color(0.05f, 0.08f, 0.2f));
        Glow(pane.GetComponent<Renderer>().material, new Color(0.02f, 0.04f, 0.12f));
        foreach (float y in new[] { 1.1f, 1.7f, 2.3f }) Box(V(-3.93f, y, 1.5f), V(0.03f, 0.06f, 1.6f), Color.white);
        foreach (float z in new[] { 0.72f, 1.5f, 2.28f }) Box(V(-3.93f, 1.7f, z), V(0.03f, 1.26f, 0.06f), Color.white);
    }

    void BuildFireplace()
    {
        Box(V(0, 0.6f, 3.97f), V(1.4f, 1.2f, 0.05f), dark);
        Box(V(-0.85f, 0.6f, 3.75f), V(0.35f, 1.2f, 0.5f), brick);
        Box(V(0.85f, 0.6f, 3.75f), V(0.35f, 1.2f, 0.5f), brick);
        Box(V(0, 1.35f, 3.72f), V(2.05f, 0.3f, 0.55f), brick);
        Box(V(0, 1.55f, 3.68f), V(2.4f, 0.1f, 0.65f), wood);
        Box(V(0, 2.4f, 3.85f), V(1.6f, 1.6f, 0.3f), brick);
        Box(V(0, 0.04f, 3.6f), V(2.4f, 0.08f, 0.8f), Color.gray);
        foreach (float x in new[] { -0.7f, 0.7f }) // stockings
        {
            Box(V(x, 1.3f, 3.42f), V(0.18f, 0.32f, 0.04f), red);
            Box(V(x, 1.45f, 3.41f), V(0.2f, 0.07f, 0.04f), Color.white);
        }
        for (int i = -1; i <= 1; i += 2)
            logs.Add(Part(PrimitiveType.Cylinder, V(i * 0.1f, 0.15f, 3.6f + i * 0.03f), V(0.14f, 0.3f, 0.14f), wood, null, V(0, i * 15, 90)));

        Box(V(-1.6f, 0.15f, 3.4f), V(0.55f, 0.3f, 0.45f), new Color(0.6f, 0.45f, 0.25f)); // log basket
        for (int i = 0; i < 3; i++)
            Part(PrimitiveType.Cylinder, V(-1.6f, i == 2 ? 0.47f : 0.36f, i == 2 ? 3.4f : 3.32f + i * 0.16f), V(0.14f, 0.24f, 0.14f), wood, null, V(0, 0, 90));

        fireLight = Lamp(V(0, 0.6f, 3.1f), new Color(1, 0.5f, 0.15f), 6, 2);
        Hotspot(V(-1.6f, 0.3f, 3.4f), V(0.65f, 0.6f, 0.55f), "Dorzuć drewna do ognia", AddWood);
        Hotspot(V(0, 0.6f, 3.4f), V(1.3f, 1.1f, 0.2f), "Dorzuć drewna do ognia", AddWood);
    }

    void BuildTree()
    {
        var green = new Color(0.07f, 0.35f, 0.17f);
        var palette = new[] { red, gold, new Color(0.15f, 0.4f, 1f), new Color(1f, 0.3f, 0.7f) };
        Part(PrimitiveType.Cylinder, V(2.4f, 0.2f, 2.7f), V(0.22f, 0.2f, 0.22f), wood);
        float[,] tiers = { { 0.35f, 0.85f, 1f }, { 0.85f, 0.68f, 0.9f }, { 1.35f, 0.5f, 0.85f } }; // y, radius, height
        for (int i = 0; i < 3; i++)
        {
            float y = tiers[i, 0], r = tiers[i, 1], h = tiers[i, 2];
            Cone(V(2.4f, y, 2.7f), r, h, green);
            for (int j = 0; j < 9; j++)
            {
                float a = (j * 40 + i * 17) * Mathf.Deg2Rad, t = 0.08f + (j % 3) * 0.2f, br = r * (1 - t) + 0.02f;
                AddBulb(V(2.4f + Mathf.Cos(a) * br, y + h * t, 2.7f + Mathf.Sin(a) * br), V(0.08f, 0.08f, 0.08f), PrimitiveType.Sphere, palette[(i + j) % 4], 0);
            }
        }
        AddBulb(V(2.4f, 2.25f, 2.7f), V(0.16f, 0.16f, 0.05f), PrimitiveType.Cube, gold, 0); // star
        AddBulb(V(2.4f, 2.25f, 2.7f), V(0.16f, 0.16f, 0.05f), PrimitiveType.Cube, gold, 45);

        Box(V(1.8f, 0.15f, 2.2f), V(0.4f, 0.3f, 0.4f), red); // presents
        Box(V(1.8f, 0.15f, 2.2f), V(0.42f, 0.31f, 0.07f), gold);
        Box(V(2.9f, 0.11f, 1.9f), V(0.35f, 0.22f, 0.35f), palette[2]);
        Box(V(2.9f, 0.11f, 1.9f), V(0.07f, 0.23f, 0.37f), Color.white);

        treeLight = Lamp(V(2.2f, 1.3f, 1.8f), new Color(1, 0.7f, 0.5f), 4, 1.5f);
        Hotspot(V(2.4f, 1.2f, 2.7f), V(1.4f, 2.3f, 1.4f), "Włącz / wyłącz lampki na choince", ToggleTree);
    }

    void BuildMug()
    {
        Part(PrimitiveType.Cylinder, V(0.8f, 0.7f, 0.5f), V(0.6f, 0.025f, 0.6f), wood); // table
        Part(PrimitiveType.Cylinder, V(0.8f, 0.35f, 0.5f), V(0.1f, 0.35f, 0.1f), wood);
        mug = new GameObject("Mug").transform;
        mug.position = V(0.8f, 0.725f, 0.5f);
        Part(PrimitiveType.Cylinder, V(0, 0.07f, 0), V(0.12f, 0.07f, 0.12f), red, mug);
        Part(PrimitiveType.Cylinder, V(0, 0.141f, 0), V(0.102f, 0.002f, 0.102f), dark, mug);
        tea = Part(PrimitiveType.Cylinder, V(0, 0.143f, 0), V(0.1f, 0.002f, 0.1f), new Color(0.75f, 0.4f, 0.1f), mug);
        Part(PrimitiveType.Cube, V(0.075f, 0.105f, 0), V(0.04f, 0.015f, 0.02f), red, mug);
        Part(PrimitiveType.Cube, V(0.075f, 0.04f, 0), V(0.04f, 0.015f, 0.02f), red, mug);
        Part(PrimitiveType.Cube, V(0.095f, 0.072f, 0), V(0.015f, 0.08f, 0.02f), red, mug);
        Hotspot(V(0.8f, 0.82f, 0.5f), V(0.3f, 0.3f, 0.3f), "Napij się herbaty (lub dolej)", UseMug);
    }

    void BuildCat()
    {
        var fur = new Color(0.85f, 0.5f, 0.2f);
        catBody = Part(PrimitiveType.Sphere, catPos + V(0, 0.15f, 0), V(0.55f, 0.3f, 0.4f), fur).transform;
        var head = catPos + V(0.27f, 0.25f, -0.1f);
        Part(PrimitiveType.Sphere, head, V(0.25f, 0.25f, 0.25f), fur);
        Part(PrimitiveType.Sphere, head + V(0, -0.03f, -0.125f), V(0.025f, 0.025f, 0.025f), new Color(1, 0.5f, 0.6f));
        eyesOpen = new GameObject("EyesOpen");
        eyesShut = new GameObject("EyesShut");
        foreach (float s in new[] { -1f, 1f })
        {
            Part(PrimitiveType.Cube, head + V(s * 0.07f, 0.115f, 0), V(0.07f, 0.07f, 0.03f), fur, null, V(0, 0, 45));
            Part(PrimitiveType.Cube, head + V(s * 0.05f, 0.025f, -0.12f), V(0.045f, 0.008f, 0.01f), dark, eyesShut.transform);
            Part(PrimitiveType.Sphere, head + V(s * 0.05f, 0.025f, -0.115f), V(0.035f, 0.035f, 0.035f), Color.green, eyesOpen.transform);
        }
        for (int i = 0; i < 7; i++) tail.Add(Part(PrimitiveType.Sphere, catPos, V(0.09f, 0.09f, 0.09f), fur).transform);
        Hotspot(catPos + V(0.05f, 0.22f, -0.05f), V(0.75f, 0.45f, 0.5f), "Pogłaszcz kota", PetCat);
    }

    void BuildRadio() // on the mantelpiece
    {
        var pos = V(0.65f, 1.72f, 3.52f);
        Box(pos, V(0.42f, 0.24f, 0.16f), red);
        Box(V(0.56f, 1.72f, 3.435f), V(0.18f, 0.17f, 0.01f), dark); // speaker
        var dial = Box(V(0.76f, 1.76f, 3.435f), V(0.12f, 0.05f, 0.01f), new Color(0.35f, 0.3f, 0.15f));
        radioDial = dial.GetComponent<Renderer>().material;
        Glow(radioDial, gold);
        Part(PrimitiveType.Sphere, V(0.76f, 1.67f, 3.44f), V(0.045f, 0.045f, 0.045f), Color.white); // knob
        Part(PrimitiveType.Cylinder, V(0.82f, 1.98f, 3.55f), V(0.012f, 0.18f, 0.012f), Color.gray, null, V(0, 0, -30)); // antenna
        Hotspot(pos, V(0.46f, 0.28f, 0.22f), "Włącz / wyłącz radio", ToggleRadio);
    }

    void BuildPicture() // left of the fireplace
    {
        float aspect = picture ? (float)picture.width / picture.height : 4f / 3;
        float w = Mathf.Min(1.2f, 0.9f * aspect), h = w / aspect;
        Box(V(-2.4f, 1.8f, 3.97f), V(w + 0.12f, h + 0.12f, 0.06f), gold);
        var photo = Part(PrimitiveType.Quad, V(-2.4f, 1.8f, 3.935f), V(w, h, 1), Color.white).GetComponent<Renderer>().material;
        if (!picture) return;
        photo.mainTexture = picture;
        photo.SetTexture("_BaseMap", picture);
        Glow(photo, Color.white * 0.25f);
        photo.SetTexture("_EmissionMap", picture);
    }

    [ContextMenu("Create Speakers")]
    void CreateSpeakers()
    {
        Vector3 fire = V(0, 0.4f, 3.5f), radio = V(0.65f, 1.72f, 3.52f), tree = V(2.4f, 1.2f, 2.7f), cup = V(0.8f, 0.8f, 0.5f);
        fireAudio = Speaker("Sound Fire Loop", fire);
        woodAudio = Speaker("Sound Add Wood", fire);
        radioAudio = Speaker("Sound Music", radio, 0.6f);
        radioSwitch = Speaker("Sound Radio Click", radio);
        windowAudio = Speaker("Sound Window Loop", V(-3.9f, 1.7f, 1.5f));
        lightsOnAudio = Speaker("Sound Lights On", tree);
        lightsOffAudio = Speaker("Sound Lights Off", tree);
        sipAudio = Speaker("Sound Sip", cup);
        refillAudio = Speaker("Sound Refill", cup);
        catAudio = Speaker("Sound Cat Purr", catPos);
#if UNITY_EDITOR
        if (!Application.isPlaying) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    // ---------- Actions ----------
    void AddWood()
    {
        fuel = Mathf.Min(fuel + 0.35f, 1.3f);
        var log = Part(PrimitiveType.Cylinder, V(-1.6f, 0.5f, 3.4f), V(0.14f, 0.3f, 0.14f), wood, null, V(0, Random.Range(-25f, 25f), 90));
        logs.Add(log);
        if (logs.Count > 4) { Destroy(logs[0]); logs.RemoveAt(0); }
        StartCoroutine(Toss(log.transform, V(Random.Range(-0.15f, 0.15f), 0.15f + (logs.Count % 3) * 0.05f, 3.6f)));
        Play(woodAudio, addWood);
    }

    IEnumerator Toss(Transform t, Vector3 to)
    {
        var from = t.position;
        for (float p = 0; p < 1; p += Time.deltaTime / 0.7f)
        {
            if (!t) yield break;
            t.position = Vector3.Lerp(from, to, p) + V(0, 0.5f, -0.6f) * Mathf.Sin(p * Mathf.PI);
            yield return null;
        }
        if (!t) yield break;
        t.position = to;
        for (int i = 0; i < 20; i++)
            Spawn(dot, to + Random.insideUnitSphere * 0.1f, V(Random.Range(-0.3f, 0.3f), Random.Range(0.4f, 1f), -0.05f), 0.03f, 0.8f, gold);
    }

    void ToggleTree()
    {
        treeOn = !treeOn;
        Play(treeOn ? lightsOnAudio : lightsOffAudio, treeOn ? lightsOn : lightsOff);
    }

    void UseMug()
    {
        if (drinking) return;
        if (sips == 0) { sips = 3; tea.SetActive(true); Play(refillAudio, refill); }
        else StartCoroutine(Drink());
    }

    IEnumerator Drink()
    {
        drinking = true;
        var home = mug.position;
        var mouth = cam.transform.position + cam.transform.forward * 0.4f - cam.transform.up * 0.2f;
        var tilt = Quaternion.AngleAxis(-45, cam.transform.right);
        yield return MoveMug(home, mouth, Quaternion.identity, tilt);
        Play(sipAudio, sip);
        yield return new WaitForSeconds(2.4f);
        yield return MoveMug(mouth, home, tilt, Quaternion.identity);
        if (--sips == 0) tea.SetActive(false);
        drinking = false;
    }

    IEnumerator MoveMug(Vector3 a, Vector3 b, Quaternion ra, Quaternion rb)
    {
        for (float p = 0; p < 1; p += Time.deltaTime / 1.2f)
        {
            float s = Mathf.SmoothStep(0, 1, p);
            mug.SetPositionAndRotation(Vector3.Lerp(a, b, s), Quaternion.Slerp(ra, rb, s));
            yield return null;
        }
        mug.SetPositionAndRotation(b, rb);
    }

    void ToggleRadio()
    {
        radioOn = !radioOn;
        radioAudio.mute = !radioOn; // the broadcast carries on while it is off
        Glow(radioDial, radioOn ? gold : Color.black);
        Play(radioSwitch, radioClick);
    }

    void PetCat()
    {
        awake = 5;
        if (!catAudio.isPlaying) Play(catAudio, catPurr);
    }

    // ---------- Every frame ----------
    void Update()
    {
        LookAndClick();

        // Fire slowly burns down
        fuel = Mathf.Max(0.15f, fuel - Time.deltaTime * 0.008f);
        fireLight.intensity = fuel * (2 + Mathf.PerlinNoise(Time.time * 6, 0) * 1.5f);
        fireAudio.volume = fireVolume * Mathf.Clamp01(0.3f + fuel * 0.6f);
        if (Every(ref flameTimer, 0.02f))
            Spawn(dot, V(Random.Range(-0.3f, 0.3f) * fuel, 0.2f, Random.Range(3.48f, 3.56f)), V(0, 0.25f + fuel * 0.35f, 0),
                0.1f + fuel * 0.18f, Random.Range(0.4f, 0.9f), Color.Lerp(new Color(1, 0.25f, 0), new Color(1, 0.85f, 0.2f), Random.value));

        // Tree twinkle
        for (int i = 0; i < bulbs.Count; i++)
            Glow(bulbs[i].mat, treeOn ? bulbs[i].color * (1.1f + Mathf.Sin(Time.time * 3 + i * 1.7f)) : Color.black);
        treeLight.intensity = treeOn ? 1.5f : 0;

        // Steam and snow
        if (sips > 0 && Every(ref steamTimer, 0.12f))
            Spawn(dot, mug.position + mug.up * 0.18f, V(Random.Range(-0.03f, 0.03f), 0.13f, 0), 0.08f, 1.8f, new Color(1, 1, 1, 0.4f));
        if (Every(ref snowTimer, 0.08f))
            Spawn(dot, V(-3.945f, 2.28f, Random.Range(0.8f, 2.2f)), V(0, -0.3f, Random.Range(-0.04f, 0.04f)), 0.05f, 3.8f, Color.white);

        // Cat
        awake -= Time.deltaTime;
        eyesOpen.SetActive(awake > 0);
        eyesShut.SetActive(awake <= 0);
        catBody.localScale = V(0.55f, 0.3f + Mathf.Sin(Time.time * (awake > 0 ? 6 : 2)) * 0.008f, 0.4f);
        float wag = awake > 0 ? Mathf.Sin(Time.time * 5) * 0.1f : 0;
        for (int i = 0; i < tail.Count; i++)
        {
            float t = i / 6f;
            tail[i].position = catPos + V(-0.26f + 0.3f * t * t, 0.06f + Mathf.Abs(wag) * t * t, -0.25f * Mathf.Sin(t * 1.57f) + wag * t * t * 0.5f);
        }
        if (awake > 0 && Every(ref heartTimer, 0.5f))
            Spawn(heart, catPos + V(Random.Range(0.1f, 0.4f), 0.5f, -0.1f), V(0, 0.25f, 0), 0.09f, 1.5f, new Color(1, 0.3f, 0.45f));

        MovePuffs();
    }

    void LookAndClick()
    {
        Vector2 mouse;
        bool down, held, up;
#if ENABLE_INPUT_SYSTEM
        var device = Mouse.current;
        if (device == null) return;
        mouse = device.position.ReadValue();
        down = device.leftButton.wasPressedThisFrame;
        held = device.leftButton.isPressed;
        up = device.leftButton.wasReleasedThisFrame;
#else
        mouse = Input.mousePosition;
        down = Input.GetMouseButtonDown(0);
        held = Input.GetMouseButton(0);
        up = Input.GetMouseButtonUp(0);
#endif
        if (down) { lastMouse = mouse; dragDistance = 0; }
        if (held)
        {
            var d = mouse - lastMouse;
            dragDistance += d.magnitude;
            yaw -= d.x * 0.15f;
            pitch = Mathf.Clamp(pitch + d.y * 0.15f, -30, 40);
            lastMouse = mouse;
        }
        cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
        hover = "";
        if (Physics.Raycast(cam.ScreenPointToRay(mouse), out var hit) && hotspots.TryGetValue(hit.collider, out var spot))
        {
            hover = spot.label;
            if (up && dragDistance < 8) spot.act();
        }
    }

    void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(0, Screen.height - 50, Screen.width, 40), hover != "" ? hover : "Przeciągnij, aby się rozejrzeć. Kliknij przedmiot, aby go użyć.", style);
    }

    // ---------- Helpers ----------
    GameObject Part(PrimitiveType type, Vector3 pos, Vector3 scale, Color color, Transform parent = null, Vector3 rot = default)
    {
        var go = GameObject.CreatePrimitive(type);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localEulerAngles = rot;
        go.GetComponent<Renderer>().material = Mat(color);
        return go;
    }

    GameObject Box(Vector3 pos, Vector3 size, Color color) => Part(PrimitiveType.Cube, pos, size, color);

    void AddBulb(Vector3 pos, Vector3 size, PrimitiveType type, Color color, float spin)
    {
        var b = Part(type, pos, size, color, null, V(0, 0, spin));
        bulbs.Add((b.GetComponent<Renderer>().material, color));
    }

    Material Mat(Color c)
    {
        var m = new Material(baseMat) { color = c };
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", 0.1f);
        m.SetFloat("_Glossiness", 0.1f);
        return m;
    }

    void Glow(Material m, Color c)
    {
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c);
    }

    void Cone(Vector3 pos, float r, float h, Color color)
    {
        const int n = 20;
        var v = new Vector3[n * 6];
        var tri = new int[n * 6];
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n;
            Vector3 p = V(Mathf.Cos(a), 0, Mathf.Sin(a)) * r, q = V(Mathf.Cos(b), 0, Mathf.Sin(b)) * r;
            int k = i * 6;
            v[k] = p; v[k + 1] = Vector3.up * h; v[k + 2] = q;
            v[k + 3] = Vector3.zero; v[k + 4] = p; v[k + 5] = q;
        }
        for (int i = 0; i < tri.Length; i++) tri[i] = i;
        var mesh = new Mesh { vertices = v, triangles = tri };
        mesh.RecalculateNormals();
        var go = new GameObject("Cone", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.position = pos;
        go.GetComponent<MeshFilter>().mesh = mesh;
        go.GetComponent<MeshRenderer>().material = Mat(color);
    }

    Light Lamp(Vector3 pos, Color color, float range, float intensity)
    {
        var l = new GameObject("Lamp").AddComponent<Light>();
        l.type = LightType.Point;
        l.transform.position = pos;
        l.color = color;
        l.range = range;
        l.intensity = intensity;
        return l;
    }

    void Hotspot(Vector3 center, Vector3 size, string label, Action act)
    {
        var go = new GameObject(label);
        go.transform.position = center;
        var box = go.AddComponent<BoxCollider>();
        box.size = size;
        hotspots[box] = (label, act);
    }

    // Reuses a saved speaker if there is one, so your volume and filters are kept
    AudioSource Speaker(string name, Vector3 pos, float volume = 1)
    {
        var child = transform.Find(name);
        if (child) return child.GetComponent<AudioSource>();
        var go = new GameObject(name);
        go.transform.SetParent(transform);
        go.transform.position = pos;
        var a = go.AddComponent<AudioSource>();
        a.playOnAwake = false;
        a.spatialBlend = 0.8f;
        a.minDistance = 3;
        a.volume = volume;
        return a;
    }

    void Play(AudioSource source, AudioClip clip) { if (clip) source.PlayOneShot(clip); }

    void Loop(AudioSource source, AudioClip clip)
    {
        if (!clip) return;
        source.clip = clip;
        source.loop = true;
        source.Play();
    }

    Sprite MakeSprite(Func<float, float, float> alpha)
    {
        var tex = new Texture2D(64, 64) { wrapMode = TextureWrapMode.Clamp };
        for (int i = 0; i < 64; i++)
            for (int j = 0; j < 64; j++)
                tex.SetPixel(i, j, new Color(1, 1, 1, alpha(i / 31.5f - 1, j / 31.5f - 1)));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 64, 64), Vector2.one * 0.5f, 64);
    }

    bool Every(ref float timer, float interval)
    {
        timer += Time.deltaTime;
        if (timer < interval) return false;
        timer = 0;
        return true;
    }

    void Spawn(Sprite sprite, Vector3 pos, Vector3 vel, float size, float life, Color color)
    {
        var sr = new GameObject("Puff").AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.transform.position = pos;
        sr.transform.localScale = Vector3.one * size;
        puffs.Add(new Puff { sr = sr, vel = vel, size = size, life = life, color = color });
    }

    void MovePuffs()
    {
        for (int i = puffs.Count - 1; i >= 0; i--)
        {
            var p = puffs[i];
            p.age += Time.deltaTime;
            if (p.age >= p.life) { Destroy(p.sr.gameObject); puffs.RemoveAt(i); continue; }
            p.sr.transform.position += p.vel * Time.deltaTime;
            p.sr.transform.rotation = cam.transform.rotation;
            var c = p.color;
            c.a *= 1 - p.age / p.life;
            p.sr.color = c;
        }
    }
}