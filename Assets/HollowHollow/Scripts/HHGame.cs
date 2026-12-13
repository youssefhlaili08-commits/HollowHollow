using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

public enum HHState { Menu, Playing, Paused, GameOver, Win }

// Starts automatically in whatever scene is open (see HHBoot).
public static class HHBoot
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Object.FindAnyObjectByType<HHGame>() != null) return;
        new GameObject("HollowHollow").AddComponent<HHGame>();
    }
}

public class HHGame : MonoBehaviour
{
    public static HHGame I;
    public HHState state = HHState.Menu;
    public HHPlayer player;

    Camera cam;
    Transform levelRoot;
    Font font;

    GameObject menuPanel, hudPanel, controlsPanel, overPanel, winPanel, pausePanel, nextPanel;
    Image[] maskIcons;
    Text orbText, overStats, winStats, timeText, nextStats, nextTitle, levelBanner, levelLabel;
    GameObject level2Button;
    RectTransform playButton;
    float bannerTime;

    // ---- Levels: text files in Assets/HollowHollow/Resources/Levels
    public static readonly string[] LevelFiles = { "Level1", "Level2" };
    public static readonly string[] LevelNames = { "The Mossy Cave", "Crystal Depths" };
    public int currentLevel;
    Vector3 gatePos;
    float levelMaxX = 119f, levelMaxY = 24f;
    HHHoldButton bLeft, bRight, bJump, bAttack;

    int orbs, totalOrbs;
    float runTime;
    float shakeTime, shakeAmp;
    Vector3 camPos;

    const float LevelMinX = -1f, LevelMinY = -1.6f;

    public bool TouchLeft { get { return bLeft != null && bLeft.held; } }
    public bool TouchRight { get { return bRight != null && bRight.held; } }
    public bool TouchJump { get { return bJump != null && bJump.held; } }
    public bool TouchAttack { get { return bAttack != null && bAttack.held; } }

    // ------------------------------------------------------------ SETUP
    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        Screen.orientation = ScreenOrientation.AutoRotation;

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        SetupCamera();
        SetupLight();
        BuildUI();
        ShowMenu();
    }

    void SetupCamera()
    {
        cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 5.2f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.07f, 0.08f, 0.13f);
        cam.transform.position = new Vector3(8, 5, -10);
        camPos = cam.transform.position;
    }

    void SetupLight()
    {
        bool hasGlobal = false;
        foreach (var l in FindObjectsByType<Light2D>())
        {
            if (l.lightType == Light2D.LightType.Global)
            {
                hasGlobal = true;
                l.intensity = 0.8f;
                l.color = new Color(0.85f, 0.9f, 1f);
            }
        }
        if (!hasGlobal)
        {
            var go = new GameObject("Global Light 2D");
            var gl = go.AddComponent<Light2D>();
            gl.lightType = Light2D.LightType.Global;
            gl.intensity = 0.8f;
            gl.color = new Color(0.85f, 0.9f, 1f);
        }
    }

    // ------------------------------------------------------------ GAME FLOW
    public void StartGame() { StartLevel(0); }
    public void StartLevel2() { StartLevel(1); }
    public void Retry() { StartLevel(currentLevel); }
    public void NextLevel() { StartLevel(currentLevel + 1); }

    public void StartLevel(int index)
    {
        Time.timeScale = 1f;
        currentLevel = Mathf.Clamp(index, 0, LevelFiles.Length - 1);
        BuildLevel();
        orbs = 0;
        runTime = 0;
        state = HHState.Playing;
        menuPanel.SetActive(false);
        overPanel.SetActive(false);
        winPanel.SetActive(false);
        nextPanel.SetActive(false);
        pausePanel.SetActive(false);
        hudPanel.SetActive(true);
        controlsPanel.SetActive(true);
        levelLabel.text = "LEVEL " + (currentLevel + 1);
        levelBanner.text = "LEVEL " + (currentLevel + 1) + "\n<size=60>" + LevelNames[currentLevel] + "</size>";
        bannerTime = 2.5f;
        UpdateHud();
        SnapCamera();
    }

    public void ShowMenu()
    {
        Time.timeScale = 1f;
        state = HHState.Menu;
        if (levelRoot != null) Destroy(levelRoot.gameObject);
        player = null;
        menuPanel.SetActive(true);
        hudPanel.SetActive(false);
        controlsPanel.SetActive(false);
        overPanel.SetActive(false);
        winPanel.SetActive(false);
        nextPanel.SetActive(false);
        pausePanel.SetActive(false);
        bool unlocked = PlayerPrefs.GetInt("hh_unlocked", 0) >= 1;
        level2Button.SetActive(unlocked);
        playButton.anchoredPosition = new Vector2(unlocked ? -260 : 0, -90);
    }

    public void GameOver()
    {
        if (state != HHState.Playing) return;
        state = HHState.GameOver;
        StartCoroutine(ShowAfter(overPanel, 0.9f));
        overStats.text = "Orbs: " + orbs + " / " + totalOrbs + "     Time: " + FormatTime(runTime);
    }

    public void Win()
    {
        if (state != HHState.Playing) return;
        state = HHState.Win;
        if (player != null) player.Freeze();
        string key = "hh_best_" + currentLevel;
        float best = PlayerPrefs.GetFloat(key, 0f);
        bool record = best <= 0f || runTime < best;
        if (record) { PlayerPrefs.SetFloat(key, runTime); best = runTime; }
        string stats = "Orbs: " + orbs + " / " + totalOrbs + "     Time: " + FormatTime(runTime) +
                       "\n" + (record ? "NEW BEST TIME!" : "Best: " + FormatTime(best));
        if (currentLevel < LevelFiles.Length - 1)
        {
            PlayerPrefs.SetInt("hh_unlocked", Mathf.Max(PlayerPrefs.GetInt("hh_unlocked", 0), currentLevel + 1));
            nextTitle.text = "LEVEL " + (currentLevel + 1) + " COMPLETE";
            nextStats.text = stats;
            StartCoroutine(ShowAfter(nextPanel, 0.6f));
        }
        else
        {
            winStats.text = stats;
            StartCoroutine(ShowAfter(winPanel, 0.6f));
        }
        PlayerPrefs.Save();
    }

    IEnumerator ShowAfter(GameObject panel, float delay)
    {
        yield return new WaitForSeconds(delay);
        controlsPanel.SetActive(false);
        panel.SetActive(true);
    }

    public void TogglePause()
    {
        if (state == HHState.Playing)
        {
            state = HHState.Paused;
            Time.timeScale = 0f;
            pausePanel.SetActive(true);
            controlsPanel.SetActive(false);
        }
        else if (state == HHState.Paused)
        {
            state = HHState.Playing;
            Time.timeScale = 1f;
            pausePanel.SetActive(false);
            controlsPanel.SetActive(true);
        }
    }

    public void CollectOrb()
    {
        orbs++;
        UpdateHud();
    }

    public void Shake(float time, float amp)
    {
        shakeTime = Mathf.Max(shakeTime, time);
        shakeAmp = Mathf.Max(shakeAmp, amp);
    }

    static string FormatTime(float t)
    {
        int m = (int)(t / 60f), s = (int)(t % 60f);
        return m.ToString("00") + ":" + s.ToString("00");
    }

    bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    bool StartPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
#endif
    }

    void Update()
    {
        if (EscapePressed() && (state == HHState.Playing || state == HHState.Paused)) TogglePause();
        if (state == HHState.Menu && StartPressed()) StartGame();
#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
        // Editor-only test shortcut: F9 = teleport next to the final gate
        if (state == HHState.Playing && player != null && Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
            player.transform.position = gatePos + new Vector3(-3f, 0.1f, 0);
        // Editor-only: F12 = save a screenshot in the project folder (Screenshots/)
        if (Keyboard.current != null && Keyboard.current.f12Key.wasPressedThisFrame)
        {
            System.IO.Directory.CreateDirectory("Screenshots");
            ScreenCapture.CaptureScreenshot("Screenshots/shot_" + System.DateTime.Now.ToString("HHmmss") + ".png");
        }
#endif
        if (bannerTime > 0)
        {
            bannerTime -= Time.unscaledDeltaTime;
            var c = levelBanner.color;
            c.a = Mathf.Clamp01(bannerTime / 0.6f);
            levelBanner.color = c;
        }
        if (state == HHState.Playing)
        {
            runTime += Time.deltaTime;
            timeText.text = FormatTime(runTime);
        }
    }

    void LateUpdate()
    {
        if (player == null) return;
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        Vector3 target = player.transform.position + new Vector3(player.facing * 1.6f, 1.4f, 0);
        target.x = Mathf.Clamp(target.x, LevelMinX + halfW, levelMaxX - halfW);
        target.y = Mathf.Clamp(target.y, LevelMinY + halfH, levelMaxY - halfH);
        target.z = -10;
        camPos = Vector3.Lerp(camPos, target, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
        Vector3 off = Vector3.zero;
        if (shakeTime > 0)
        {
            shakeTime -= Time.unscaledDeltaTime;
            off = (Vector3)(Random.insideUnitCircle * shakeAmp);
            if (shakeTime <= 0) shakeAmp = 0;
        }
        cam.transform.position = camPos + off;
    }

    void SnapCamera()
    {
        if (player == null) return;
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        Vector3 t = player.transform.position + new Vector3(1.6f, 1.4f, 0);
        t.x = Mathf.Clamp(t.x, LevelMinX + halfW, levelMaxX - halfW);
        t.y = Mathf.Clamp(t.y, LevelMinY + halfH, levelMaxY - halfH);
        t.z = -10;
        camPos = t;
        cam.transform.position = t;
    }

    // ------------------------------------------------------------ LEVEL
    void BuildLevel()
    {
        if (levelRoot != null) Destroy(levelRoot.gameObject);
        levelRoot = new GameObject("Level " + (currentLevel + 1)).transform;
        player = null;
        totalOrbs = 0;
        bool crystal = currentLevel == 1;
        tileTint = crystal ? new Color(0.78f, 0.76f, 1f) : Color.white;
        lampColor = crystal ? new Color(0.55f, 0.85f, 1f) : new Color(1f, 0.82f, 0.5f);
        cam.backgroundColor = crystal ? new Color(0.08f, 0.06f, 0.15f) : new Color(0.07f, 0.08f, 0.13f);

        var file = Resources.Load<TextAsset>("Levels/" + LevelFiles[currentLevel]);
        string[] raw = file != null ? file.text.Replace("\r", "").Split('\n') : new[] { "P....G", "######" };
        var rows = new System.Collections.Generic.List<string>();
        foreach (var r in raw) if (r.Trim().Length > 0) rows.Add(r.TrimEnd());
        int H = rows.Count, W = 0;
        foreach (var r in rows) W = Mathf.Max(W, r.Length);
        map = new char[W, H];
        for (int row = 0; row < H; row++)
            for (int x = 0; x < W; x++)
                map[x, H - 1 - row] = x < rows[row].Length ? rows[row][x] : '.';
        mapW = W; mapH = H;
        levelMaxX = W + 1f;
        levelMaxY = H + 3f;

        // backgrounds + ambience
        Background(0, 0.85f, -30, crystal ? new Color(0.75f, 0.6f, 1f) : Color.white);
        Background(1, 0.6f, -20, crystal ? new Color(0.8f, 0.65f, 1f) : Color.white);
        var spores = new GameObject("Spores");
        spores.transform.SetParent(levelRoot, false);
        spores.AddComponent<HHSpores>();

        // side walls
        WallCollider(-3f, -1f);
        WallCollider(W, W + 2f);

        // solid ground: one collider per horizontal run of '#'
        for (int y = 0; y < H; y++)
        {
            int x = 0;
            while (x < W)
            {
                if (!IsSolid(x, y)) { x++; continue; }
                int x0 = x;
                while (x < W && IsSolid(x, y)) x++;
                SolidRun(x0, x - 1, y);
            }
        }

        // everything else
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                char c = map[x, y];
                switch (c)
                {
                    case '^': Spike(x, y); break;
                    case 'o': Orb(x + 0.5f, y + 0.5f); break;
                    case 'h': Heal(x + 0.5f, y + 0.6f); break;
                    case 'c': Crawler(x, y); break;
                    case 'f': Fly(x + 0.5f, y + 0.5f); break;
                    case 'L': Lantern(x + 0.5f, y); break;
                    case 'G': Gate(x + 0.5f, y); gatePos = new Vector3(x + 0.5f, y, 0); break;
                    case 'M': Mover(x, y, new Vector2(5, 0)); break;
                    case 'V': Mover(x, y, new Vector2(0, 5)); break;
                    case 'P': SpawnPlayer(new Vector3(x + 0.5f, y + 0.05f, 0)); break;
                }
            }
        if (player == null) SpawnPlayer(new Vector3(1.5f, H, 0));
    }

    char[,] map;
    int mapW, mapH;
    Color tileTint = Color.white, lampColor;

    bool IsSolid(int x, int y)
    {
        if (x < 0 || x >= mapW) return true;
        if (y < 0) return y >= -4 && IsSolid(x, 0);
        if (y >= mapH) return false;
        return map[x, y] == '#';
    }

    void SpawnPlayer(Vector3 pos)
    {
        var pgo = new GameObject("Player");
        pgo.transform.SetParent(levelRoot, false);
        pgo.transform.position = pos;
        player = pgo.AddComponent<HHPlayer>();
        player.Init();
        var pl = new GameObject("PlayerLight");
        pl.transform.SetParent(pgo.transform, false);
        pl.transform.localPosition = new Vector3(0, 0.8f, 0);
        AddPointLight(pl, new Color(0.7f, 0.82f, 1f), 4.5f, 0.55f);
    }

    void WallCollider(float x0, float x1)
    {
        var go = Obj("Wall", new Vector3((x0 + x1) * 0.5f, 10f, 0));
        var bc = go.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(x1 - x0, 40f);
    }

    void SolidRun(int x0, int x1, int y)
    {
        // the bottom row continues down out of sight
        int yBottom = y == 0 ? -4 : y;
        var parent = Obj("Ground", new Vector3((x0 + x1 + 1) * 0.5f, (yBottom + y + 1) * 0.5f, 0));
        var bc = parent.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(x1 - x0 + 1, y - yBottom + 1);
        for (int ty = Mathf.Max(yBottom, -2); ty <= y; ty++)
            for (int x = x0; x <= x1; x++)
            {
                var t = new GameObject("t");
                t.transform.SetParent(parent.transform, false);
                t.transform.position = new Vector3(x + 0.5f, ty + 0.5f, 0);
                var sr = t.AddComponent<SpriteRenderer>();
                bool top = ty == y && !IsSolid(x, y + 1);
                sr.sprite = HHArt.Tile(top, Mathf.Abs(x * 7 + ty * 13) % 4);
                sr.color = tileTint;
            }
    }

    GameObject Obj(string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(levelRoot, false);
        go.transform.position = pos;
        return go;
    }

    void Spike(int x, int y)
    {
        var go = Obj("Spikes", new Vector3(x + 0.5f, y, 0));
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = HHArt.Spikes();
        sr.sortingOrder = 1;
        sr.color = tileTint;
        var bc = go.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;
        bc.size = new Vector2(0.85f, 0.45f);
        bc.offset = new Vector2(0, 0.25f);
        go.AddComponent<HHHazard>();
    }

    void Mover(int x, int y, Vector2 travel)
    {
        var start = new Vector2(x + 1.5f, y + 0.5f);
        var go = Obj("MovingPlatform", start);
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var bc = go.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(3f, 1f);
        for (int i = 0; i < 3; i++)
        {
            var t = new GameObject("t");
            t.transform.SetParent(go.transform, false);
            t.transform.localPosition = new Vector3(i - 1f, 0, 0);
            var sr = t.AddComponent<SpriteRenderer>();
            sr.sprite = HHArt.Tile(true, i);
            sr.color = new Color(tileTint.r * 0.9f, tileTint.g * 1f, tileTint.b * 1.1f);
            sr.sortingOrder = 1;
        }
        var m = go.AddComponent<HHMover>();
        m.a = start;
        m.b = start + travel;
        m.speed = 2f;
    }

    void Orb(float x, float y)
    {
        var go = Obj("Orb", new Vector3(x, y, 0));
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = HHArt.Orb();
        sr.sortingOrder = 2;
        var cc = go.AddComponent<CircleCollider2D>();
        cc.isTrigger = true;
        cc.radius = 0.3f;
        go.AddComponent<HHPickup>().kind = 0;
        totalOrbs++;
    }

    void Heal(float x, float y)
    {
        var go = Obj("HealMask", new Vector3(x, y, 0));
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = HHArt.MaskIcon(true);
        sr.sortingOrder = 2;
        var cc = go.AddComponent<CircleCollider2D>();
        cc.isTrigger = true;
        cc.radius = 0.4f;
        go.AddComponent<HHPickup>().kind = 1;
        AddPointLight(go, new Color(1f, 0.9f, 0.9f), 2f, 0.6f);
    }

    void Crawler(int tx, int ty)
    {
        int left = tx, right = tx;
        while (left - 1 >= 0 && !IsSolid(left - 1, ty) && map[left - 1, ty] != '^' && IsSolid(left - 1, ty - 1)) left--;
        while (right + 1 < mapW && !IsSolid(right + 1, ty) && map[right + 1, ty] != '^' && IsSolid(right + 1, ty - 1)) right++;
        var go = Obj("Crawler", new Vector3(tx + 0.5f, ty, 0));
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = HHArt.Crawler(0);
        sr.sortingOrder = 3;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        var bc = go.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;
        bc.size = new Vector2(1.1f, 0.7f);
        bc.offset = new Vector2(0, 0.36f);
        var c = go.AddComponent<HHCrawler>();
        c.minX = left + 0.6f;
        c.maxX = right + 0.4f;
        c.hp = 2;
    }

    void Fly(float x, float y)
    {
        var go = Obj("Fly", new Vector3(x, y, 0));
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = HHArt.Fly(0);
        sr.sortingOrder = 3;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        var cc = go.AddComponent<CircleCollider2D>();
        cc.isTrigger = true;
        cc.radius = 0.35f;
        var f = go.AddComponent<HHFly>();
        f.home = new Vector3(x, y, 0);
        f.hp = 2;
        AddPointLight(go, new Color(1f, 0.95f, 0.6f), 1.6f, 0.5f);
    }

    void Lantern(float x, float y)
    {
        var go = Obj("Lantern", new Vector3(x, y, 0));
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = HHArt.Lantern();
        sr.sortingOrder = -2;
        var l = new GameObject("Light");
        l.transform.SetParent(go.transform, false);
        l.transform.localPosition = new Vector3(0, 1.1f, 0);
        AddPointLight(l, lampColor, 4f, 0.9f);
    }

    void Gate(float x, float y)
    {
        var go = Obj("Gate", new Vector3(x, y, 0));
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = HHArt.Gate();
        sr.sortingOrder = -2;
        var bc = go.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;
        bc.size = new Vector2(0.8f, 2f);
        bc.offset = new Vector2(0, 1f);
        go.AddComponent<HHGate>();
        var l = new GameObject("Light");
        l.transform.SetParent(go.transform, false);
        l.transform.localPosition = new Vector3(0, 1.3f, 0);
        AddPointLight(l, new Color(0.6f, 0.8f, 1f), 5f, 1.2f);
    }

    void Background(int layer, float factor, int order, Color tint)
    {
        var sprite = HHArt.Background(layer);
        float w = sprite.bounds.size.x;
        float span = (levelMaxX - LevelMinX) * (1f - factor) + 60f;
        int count = Mathf.CeilToInt(span / w) + 2;
        for (int i = 0; i < count; i++)
        {
            var go = Obj("BG" + layer, Vector3.zero);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.color = tint;
            var px = go.AddComponent<HHParallax>();
            px.factor = factor;
            px.baseX = -30f + i * w;
            px.yOffset = -sprite.bounds.size.y * 0.5f;
        }
    }

    static void AddPointLight(GameObject go, Color c, float radius, float intensity)
    {
        var l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.pointLightOuterRadius = radius;
        l.pointLightInnerRadius = radius * 0.15f;
    }

    // ------------------------------------------------------------ UI
    public void UpdateHud()
    {
        if (player != null && maskIcons != null)
            for (int i = 0; i < maskIcons.Length; i++)
                maskIcons[i].sprite = HHArt.MaskIcon(i < player.hp);
        if (orbText != null) orbText.text = orbs + " / " + totalOrbs;
    }

    void BuildUI()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        var cgo = new GameObject("UI");
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = cgo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();
        var root = cgo.transform;

        Color gold = new Color(1f, 0.86f, 0.5f);
        Color pale = new Color(0.86f, 0.9f, 1f);

        // HUD
        hudPanel = Panel(root, "HUD", new Color(0, 0, 0, 0), false);
        maskIcons = new Image[5];
        for (int i = 0; i < 5; i++)
        {
            var img = Img(hudPanel.transform, HHArt.MaskIcon(true), new Vector2(0, 1), new Vector2(80 + i * 72, -76), new Vector2(60, 75));
            img.preserveAspect = true;
            maskIcons[i] = img;
        }
        Img(hudPanel.transform, HHArt.Orb(), new Vector2(0, 1), new Vector2(84, -160), new Vector2(54, 54));
        orbText = Label(hudPanel.transform, "0 / 0", 44, pale, new Vector2(0, 1), new Vector2(260, -160), new Vector2(220, 60));
        orbText.alignment = TextAnchor.MiddleLeft;
        timeText = Label(hudPanel.transform, "00:00", 40, pale, new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(300, 60));
        levelLabel = Label(hudPanel.transform, "LEVEL 1", 30, new Color(0.6f, 0.66f, 0.8f), new Vector2(0.5f, 1), new Vector2(0, -105), new Vector2(300, 40));
        levelBanner = Label(hudPanel.transform, "", 110, pale, new Vector2(0.5f, 0.5f), new Vector2(0, 180), new Vector2(1600, 260));
        levelBanner.supportRichText = true;
        levelBanner.fontStyle = FontStyle.Bold;
        levelBanner.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(5, -5);
        Btn(hudPanel.transform, "II", new Vector2(1, 1), new Vector2(-90, -80), new Vector2(110, 110), TogglePause);

        // touch controls
        controlsPanel = Panel(root, "TouchControls", new Color(0, 0, 0, 0), false);
        bLeft = Touch(controlsPanel.transform, "<", new Vector2(0, 0), new Vector2(170, 170), 210);
        bRight = Touch(controlsPanel.transform, ">", new Vector2(0, 0), new Vector2(410, 170), 210);
        bAttack = Touch(controlsPanel.transform, "ATK", new Vector2(1, 0), new Vector2(-420, 150), 200);
        bJump = Touch(controlsPanel.transform, "JUMP", new Vector2(1, 0), new Vector2(-180, 230), 220);

        // MENU
        menuPanel = Panel(root, "Menu", new Color(0.04f, 0.05f, 0.09f, 1f), true);
        var heroImg = Img(menuPanel.transform, HHArt.Hero("idle", 0), new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(200, 200));
        heroImg.preserveAspect = true;
        var title = Label(menuPanel.transform, "HOLLOWHOLLOW", 140, pale, new Vector2(0.5f, 0.5f), new Vector2(0, 390), new Vector2(1600, 180));
        title.fontStyle = FontStyle.Bold;
        title.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(6, -6);
        Label(menuPanel.transform, "A tiny tale beneath the stones", 44, new Color(0.6f, 0.66f, 0.8f), new Vector2(0.5f, 0.5f), new Vector2(0, 280), new Vector2(1400, 60));
        playButton = (RectTransform)Btn(menuPanel.transform, "PLAY", new Vector2(0.5f, 0.5f), new Vector2(-260, -90), new Vector2(460, 120), StartGame).transform;
        level2Button = Btn(menuPanel.transform, "LEVEL 2", new Vector2(0.5f, 0.5f), new Vector2(260, -90), new Vector2(460, 120), StartLevel2).gameObject;
        Btn(menuPanel.transform, "QUIT", new Vector2(0.5f, 0.5f), new Vector2(0, -235), new Vector2(460, 120), Application.Quit);
        Label(menuPanel.transform, "Reach the glowing gate at the end of the cave.\nPC: A/D move  -  Space jump  -  J attack  -  Esc pause",
            32, new Color(0.55f, 0.6f, 0.75f), new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(1700, 120));

        // GAME OVER
        overPanel = Panel(root, "GameOver", new Color(0.05f, 0, 0.02f, 0.82f), true);
        var go1 = Label(overPanel.transform, "GAME OVER", 150, new Color(0.95f, 0.35f, 0.4f), new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(1600, 190));
        go1.fontStyle = FontStyle.Bold;
        go1.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(6, -6);
        Label(overPanel.transform, "Your mask has shattered...", 46, pale, new Vector2(0.5f, 0.5f), new Vector2(0, 140), new Vector2(1400, 70));
        overStats = Label(overPanel.transform, "", 42, pale, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1400, 70));
        Btn(overPanel.transform, "RETRY", new Vector2(0.5f, 0.5f), new Vector2(0, -100), new Vector2(460, 120), Retry);
        Btn(overPanel.transform, "MENU", new Vector2(0.5f, 0.5f), new Vector2(0, -250), new Vector2(460, 120), ShowMenu);

        // WIN
        winPanel = Panel(root, "Win", new Color(0.02f, 0.04f, 0.1f, 0.85f), true);
        var w1 = Label(winPanel.transform, "YOU ESCAPED!", 140, gold, new Vector2(0.5f, 0.5f), new Vector2(0, 270), new Vector2(1600, 180));
        w1.fontStyle = FontStyle.Bold;
        w1.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(6, -6);
        winStats = Label(winPanel.transform, "", 46, pale, new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(1400, 140));
        Btn(winPanel.transform, "PLAY AGAIN", new Vector2(0.5f, 0.5f), new Vector2(0, -100), new Vector2(520, 120), StartGame);
        Btn(winPanel.transform, "MENU", new Vector2(0.5f, 0.5f), new Vector2(0, -250), new Vector2(520, 120), ShowMenu);

        // LEVEL COMPLETE
        nextPanel = Panel(root, "LevelComplete", new Color(0.02f, 0.05f, 0.08f, 0.85f), true);
        nextTitle = Label(nextPanel.transform, "LEVEL 1 COMPLETE", 120, gold, new Vector2(0.5f, 0.5f), new Vector2(0, 270), new Vector2(1700, 170));
        nextTitle.fontStyle = FontStyle.Bold;
        nextTitle.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(6, -6);
        nextStats = Label(nextPanel.transform, "", 46, pale, new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(1400, 140));
        Btn(nextPanel.transform, "NEXT LEVEL", new Vector2(0.5f, 0.5f), new Vector2(0, -100), new Vector2(520, 120), NextLevel);
        Btn(nextPanel.transform, "MENU", new Vector2(0.5f, 0.5f), new Vector2(0, -250), new Vector2(520, 120), ShowMenu);

        // PAUSE
        pausePanel = Panel(root, "Pause", new Color(0, 0, 0, 0.7f), true);
        Label(pausePanel.transform, "PAUSED", 120, pale, new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(1200, 160));
        Btn(pausePanel.transform, "RESUME", new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(460, 120), TogglePause);
        Btn(pausePanel.transform, "MENU", new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(460, 120), ShowMenu);
    }

    GameObject Panel(Transform parent, string name, Color bg, bool blocks)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        if (blocks || bg.a > 0)
        {
            var img = go.AddComponent<Image>();
            img.color = bg;
            img.raycastTarget = blocks;
        }
        return go;
    }

    RectTransform Rt(GameObject go, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    Image Img(Transform parent, Sprite s, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject("Image", typeof(RectTransform));
        Rt(go, parent, anchor, pos, size);
        var img = go.AddComponent<Image>();
        img.sprite = s;
        img.raycastTarget = false;
        return img;
    }

    Text Label(Transform parent, string s, int size, Color c, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        Rt(go, parent, anchor, pos, box);
        var t = go.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.color = c;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.text = s;
        return t;
    }

    Button Btn(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction action)
    {
        var go = new GameObject("Button_" + label, typeof(RectTransform));
        Rt(go, parent, anchor, pos, size);
        var img = go.AddComponent<Image>();
        img.sprite = HHArt.Round();
        img.type = Image.Type.Sliced;
        img.color = new Color(0.86f, 0.89f, 0.97f);
        var b = go.AddComponent<Button>();
        var cb = b.colors;
        cb.highlightedColor = new Color(1f, 0.95f, 0.8f);
        cb.pressedColor = new Color(0.65f, 0.7f, 0.85f);
        b.colors = cb;
        b.onClick.AddListener(action);
        var t = Label(go.transform, label, 52, new Color(0.08f, 0.09f, 0.14f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        t.fontStyle = FontStyle.Bold;
        return b;
    }

    HHHoldButton Touch(Transform parent, string label, Vector2 anchor, Vector2 pos, float size)
    {
        var go = new GameObject("Touch_" + label, typeof(RectTransform));
        Rt(go, parent, anchor, pos, new Vector2(size, size));
        var img = go.AddComponent<Image>();
        img.sprite = HHArt.Circle();
        img.color = new Color(0.85f, 0.9f, 1f, 0.18f);
        var hb = go.AddComponent<HHHoldButton>();
        var t = Label(go.transform, label, label.Length > 1 ? 44 : 80, new Color(1, 1, 1, 0.85f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
        t.fontStyle = FontStyle.Bold;
        return hb;
    }
}
