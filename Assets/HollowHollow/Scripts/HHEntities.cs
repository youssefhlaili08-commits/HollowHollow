using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ---------------------------------------------------------------- ENEMIES
public class HHEnemy : MonoBehaviour
{
    public int hp = 2;
    public bool dead;
    protected SpriteRenderer sr;
    protected float flash;
    protected float knock;
    protected float knockDir;

    protected virtual void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    public virtual void Hit(int dmg, int dir)
    {
        if (dead) return;
        hp -= dmg;
        flash = 0.12f;
        knock = 0.15f;
        knockDir = dir;
        if (HHGame.I != null) HHGame.I.Shake(0.08f, 0.08f);
        if (hp <= 0) StartCoroutine(Die());
    }

    protected void UpdateFlash()
    {
        if (sr == null) return;
        if (flash > 0)
        {
            flash -= Time.deltaTime;
            sr.color = new Color(1f, 0.55f, 0.55f);
        }
        else if (!dead) sr.color = Color.white;
    }

    IEnumerator Die()
    {
        dead = true;
        foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
        float t = 0;
        Vector3 start = transform.position;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            transform.position = start + new Vector3(knockDir * t * 2f, t * 1.5f, 0);
            transform.Rotate(0, 0, -knockDir * 360f * Time.deltaTime);
            if (sr) sr.color = new Color(1, 1, 1, 1f - t * 2f);
            yield return null;
        }
        Destroy(gameObject);
    }
}

public class HHCrawler : HHEnemy
{
    public float minX, maxX;
    public float speed = 1.6f;
    int dir = 1;
    float anim;

    void Update()
    {
        if (dead || HHGame.I == null || HHGame.I.state != HHState.Playing) return;
        UpdateFlash();
        var pos = transform.position;
        if (knock > 0)
        {
            knock -= Time.deltaTime;
            pos.x += knockDir * 5f * Time.deltaTime;
        }
        else
        {
            pos.x += dir * speed * Time.deltaTime;
        }
        if (pos.x > maxX) { pos.x = maxX; dir = -1; }
        if (pos.x < minX) { pos.x = minX; dir = 1; }
        transform.position = pos;
        anim += Time.deltaTime;
        sr.sprite = HHArt.Crawler(((int)(anim * 6)) % 2);
        sr.flipX = dir < 0;
    }
}

public class HHFly : HHEnemy
{
    public Vector3 home;
    float t;

    void Update()
    {
        if (dead || HHGame.I == null || HHGame.I.state != HHState.Playing) return;
        UpdateFlash();
        t += Time.deltaTime;
        var pl = HHGame.I.player;
        Vector3 target = home + new Vector3(Mathf.Sin(t * 0.8f) * 1.5f, Mathf.Sin(t * 1.7f) * 0.6f, 0);
        float spd = 1.5f;
        if (pl != null && !pl.dead && Vector2.Distance(pl.transform.position, transform.position) < 7f)
        {
            target = pl.transform.position + Vector3.up * 0.7f;
            spd = 2.3f;
        }
        var pos = transform.position;
        if (knock > 0)
        {
            knock -= Time.deltaTime;
            pos.x += knockDir * 7f * Time.deltaTime;
        }
        else pos = Vector3.MoveTowards(pos, target, spd * Time.deltaTime);
        sr.flipX = target.x < pos.x;
        transform.position = pos;
        sr.sprite = HHArt.Fly(((int)(t * 14)) % 2);
    }
}

// ---------------------------------------------------------------- WORLD OBJECTS
public class HHHazard : MonoBehaviour { }

public class HHPickup : MonoBehaviour
{
    public int kind; // 0 = soul orb, 1 = heal mask
    Vector3 basePos;
    float t;

    void Start()
    {
        basePos = transform.position;
        t = Random.value * 6f;
    }

    void Update()
    {
        t += Time.deltaTime;
        transform.position = basePos + Vector3.up * Mathf.Sin(t * 3f) * 0.12f;
    }
}

public class HHGate : MonoBehaviour { }

// Moving platform: 'M' in a level file moves right and back, 'V' moves up and back.
public class HHMover : MonoBehaviour
{
    public Vector2 a, b;
    public float speed = 2f;
    public Vector2 velocity;
    Rigidbody2D rb;
    float t;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        if (HHGame.I == null || HHGame.I.state != HHState.Playing) { velocity = Vector2.zero; return; }
        t += Time.fixedDeltaTime;
        float len = Mathf.Max(0.01f, Vector2.Distance(a, b));
        float p = Mathf.PingPong(t * speed / len, 1f);
        Vector2 target = Vector2.Lerp(a, b, Mathf.SmoothStep(0f, 1f, p));
        velocity = (target - rb.position) / Time.fixedDeltaTime;
        rb.MovePosition(target);
    }
}


public class HHParallax : MonoBehaviour
{
    public float factor;
    public float baseX;
    public float yOffset;

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        var c = cam.transform.position;
        transform.position = new Vector3(baseX + c.x * factor, c.y + yOffset, transform.position.z);
    }
}

public class HHSpores : MonoBehaviour
{
    Transform[] spores;
    Vector2[] offs;
    float[] speeds;

    void Start()
    {
        int n = 34;
        spores = new Transform[n];
        offs = new Vector2[n];
        speeds = new float[n];
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject("spore");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = HHArt.Orb();
            sr.sortingOrder = -5;
            sr.color = new Color(0.7f, 0.85f, 1f, Random.Range(0.25f, 0.6f));
            float s = Random.Range(0.12f, 0.28f);
            go.transform.localScale = new Vector3(s, s, 1);
            offs[i] = new Vector2(Random.Range(-13f, 13f), Random.Range(-8f, 8f));
            speeds[i] = Random.Range(0.2f, 0.6f);
            spores[i] = go.transform;
        }
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector2 c = cam.transform.position;
        for (int i = 0; i < spores.Length; i++)
        {
            offs[i].y += speeds[i] * Time.deltaTime;
            if (offs[i].y > 8f) offs[i].y = -8f;
            float x = offs[i].x + Mathf.Sin(Time.time * 0.6f + i) * 0.5f;
            // wrap around the camera horizontally (slow parallax)
            float wx = Mathf.Repeat(x - c.x * 0.3f + 13f, 26f) - 13f;
            spores[i].position = new Vector3(c.x + wx, c.y + offs[i].y, 0);
        }
    }
}

// ---------------------------------------------------------------- TOUCH BUTTON
public class HHHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public bool held;
    Image img;
    Color baseColor;

    void Awake()
    {
        img = GetComponent<Image>();
        if (img) baseColor = img.color;
    }

    public void OnPointerDown(PointerEventData e) { held = true; Tint(); }
    public void OnPointerUp(PointerEventData e) { held = false; Tint(); }
    public void OnPointerExit(PointerEventData e) { held = false; Tint(); }

    void OnDisable() { held = false; Tint(); }

    void Tint()
    {
        if (img == null) return;
        img.color = held ? new Color(baseColor.r, baseColor.g, baseColor.b, Mathf.Min(1f, baseColor.a + 0.25f)) : baseColor;
    }
}
