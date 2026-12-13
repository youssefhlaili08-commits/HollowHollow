using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class HHPlayer : MonoBehaviour
{
    public int maxHp = 5;
    public int hp;
    public bool dead;
    public int facing = 1;

    Rigidbody2D rb;
    BoxCollider2D col;
    SpriteRenderer sr;
    GameObject slash;

    const float Speed = 7.2f;
    const float JumpVel = 15.5f;
    const float MaxFall = -22f;

    float h;
    bool grounded;
    float coyote, jumpBuffer;
    float invuln, knockTimer;
    float attackTimer, attackCd;
    float anim;
    bool prevJump, prevAttack;
    bool frozen;
    HHMover carrier;

    public void Init()
    {
        hp = maxHp;
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = HHArt.Hero("idle", 0);
        sr.sortingOrder = 5;

        rb = gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        col = gameObject.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.55f, 1.05f);
        col.offset = new Vector2(0f, 0.53f);
        var mat = new PhysicsMaterial2D("noFriction") { friction = 0f, bounciness = 0f };
        col.sharedMaterial = mat;

        slash = new GameObject("Slash");
        slash.transform.SetParent(transform, false);
        var ssr = slash.AddComponent<SpriteRenderer>();
        ssr.sprite = HHArt.Slash();
        ssr.sortingOrder = 6;
        slash.SetActive(false);
    }

    public void Freeze()
    {
        frozen = true;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
    }

    void ReadInput(out float hx, out bool jumpHeld, out bool attackHeld)
    {
        hx = 0; jumpHeld = false; attackHeld = false;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed || kb.qKey.isPressed) hx -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) hx += 1;
            jumpHeld |= kb.spaceKey.isPressed || kb.wKey.isPressed || kb.zKey.isPressed || kb.upArrowKey.isPressed;
            attackHeld |= kb.jKey.isPressed || kb.xKey.isPressed || kb.kKey.isPressed;
        }
        var gp = Gamepad.current;
        if (gp != null)
        {
            float sx = gp.leftStick.x.ReadValue() + gp.dpad.x.ReadValue();
            if (Mathf.Abs(sx) > 0.3f) hx += Mathf.Sign(sx);
            jumpHeld |= gp.buttonSouth.isPressed;
            attackHeld |= gp.buttonWest.isPressed;
        }
#else
        hx += Input.GetAxisRaw("Horizontal");
        jumpHeld |= Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        attackHeld |= Input.GetKey(KeyCode.J) || Input.GetKey(KeyCode.X);
#endif
        var g = HHGame.I;
        if (g != null)
        {
            if (g.TouchLeft) hx -= 1;
            if (g.TouchRight) hx += 1;
            jumpHeld |= g.TouchJump;
            attackHeld |= g.TouchAttack;
        }
        hx = Mathf.Clamp(hx, -1f, 1f);
    }

    void Update()
    {
        if (frozen || dead || HHGame.I == null || HHGame.I.state != HHState.Playing) return;

        bool jumpHeld, attackHeld;
        ReadInput(out h, out jumpHeld, out attackHeld);
        bool jumpDown = jumpHeld && !prevJump;
        bool attackDown = attackHeld && !prevAttack;
        prevJump = jumpHeld;
        prevAttack = attackHeld;

        float dt = Time.deltaTime;
        invuln -= dt; knockTimer -= dt; attackTimer -= dt; attackCd -= dt;
        coyote -= dt; jumpBuffer -= dt;

        // ground check
        Bounds b = col.bounds;
        grounded = false;
        carrier = null;
        var hits = Physics2D.OverlapBoxAll(new Vector2(b.center.x, b.min.y - 0.04f), new Vector2(b.size.x * 0.9f, 0.08f), 0f);
        foreach (var c in hits)
        {
            if (c == col || c.isTrigger) continue;
            var m = c.GetComponent<HHMover>();
            float relVy = rb.linearVelocity.y - (m != null ? m.velocity.y : 0f);
            if (relVy > 0.1f) continue;
            grounded = true;
            if (m != null) carrier = m;
        }
        if (grounded) coyote = 0.1f;

        if (h > 0.1f) facing = 1;
        else if (h < -0.1f) facing = -1;

        // jump
        if (jumpDown) jumpBuffer = 0.12f;
        if (jumpBuffer > 0 && coyote > 0)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, JumpVel);
            jumpBuffer = 0; coyote = 0;
        }
        if (!jumpHeld && rb.linearVelocity.y > 0)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f);

        // attack
        if (attackDown && attackCd <= 0) DoAttack();
        slash.SetActive(attackTimer > 0);

        // animation
        anim += dt;
        if (attackTimer > 0) sr.sprite = HHArt.Hero("attack", 0);
        else if (!grounded) sr.sprite = HHArt.Hero(rb.linearVelocity.y > 0 ? "jump" : "fall", 0);
        else if (Mathf.Abs(h) > 0.1f) sr.sprite = HHArt.Hero("run", ((int)(anim * 12)) % 4);
        else sr.sprite = HHArt.Hero("idle", ((int)(anim * 2)) % 2);
        sr.flipX = facing < 0;
        sr.color = (invuln > 0 && ((int)(invuln * 15)) % 2 == 0) ? new Color(1, 1, 1, 0.35f) : Color.white;

        if (transform.position.y < -7f) Die();
    }

    void FixedUpdate()
    {
        if (frozen || dead || rb == null) return;
        if (HHGame.I == null || HHGame.I.state != HHState.Playing) return;
        var v = rb.linearVelocity;
        if (knockTimer <= 0) v.x = h * Speed + (carrier != null ? carrier.velocity.x : 0f);
        if (carrier != null && carrier.velocity.y < 0 && v.y <= 0) v.y = Mathf.Min(v.y, carrier.velocity.y);
        if (v.y < MaxFall) v.y = MaxFall;
        rb.linearVelocity = v;
    }

    void DoAttack()
    {
        attackCd = 0.3f;
        attackTimer = 0.16f;
        slash.transform.localPosition = new Vector3(facing * 0.55f, 0.55f, 0);
        slash.transform.localScale = new Vector3(facing, 1, 1);
        Vector2 center = (Vector2)transform.position + new Vector2(facing * 0.95f, 0.55f);
        var hits = Physics2D.OverlapBoxAll(center, new Vector2(1.4f, 1.1f), 0f);
        var done = new HashSet<HHEnemy>();
        foreach (var c in hits)
        {
            var e = c.GetComponentInParent<HHEnemy>();
            if (e != null && !e.dead && !done.Contains(e))
            {
                done.Add(e);
                e.Hit(1, facing);
            }
        }
        if (done.Count > 0 && knockTimer <= 0)
        {
            // small recoil
            rb.linearVelocity = new Vector2(-facing * 4f, rb.linearVelocity.y);
            knockTimer = 0.08f;
        }
    }

    public void Hurt(Vector2 from, bool spikes)
    {
        if (invuln > 0 || dead || frozen) return;
        hp--;
        HHGame.I.UpdateHud();
        HHGame.I.Shake(0.25f, 0.2f);
        if (hp <= 0) { Die(); return; }
        invuln = 1.1f;
        knockTimer = 0.22f;
        float dir = Mathf.Sign(transform.position.x - from.x);
        if (dir == 0) dir = -facing;
        rb.linearVelocity = spikes ? new Vector2(dir * 3f, 14f) : new Vector2(dir * 8f, 9f);
    }

    public void Heal()
    {
        hp = Mathf.Min(maxHp, hp + 1);
        HHGame.I.UpdateHud();
    }

    void Die()
    {
        if (dead) return;
        dead = true;
        hp = 0;
        HHGame.I.UpdateHud();
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;
        sr.color = new Color(1f, 0.4f, 0.4f, 0.7f);
        slash.SetActive(false);
        HHGame.I.Shake(0.4f, 0.3f);
        HHGame.I.GameOver();
    }

    void OnTriggerStay2D(Collider2D o)
    {
        if (dead || frozen) return;
        var e = o.GetComponentInParent<HHEnemy>();
        if (e != null && !e.dead) { Hurt(o.transform.position, false); return; }
        if (o.GetComponent<HHHazard>() != null) Hurt(o.transform.position, true);
    }

    void OnTriggerEnter2D(Collider2D o)
    {
        if (dead || frozen) return;
        var p = o.GetComponent<HHPickup>();
        if (p != null)
        {
            if (p.kind == 1) { if (hp >= maxHp) return; Heal(); }
            else HHGame.I.CollectOrb();
            Destroy(o.gameObject);
            return;
        }
        if (o.GetComponent<HHGate>() != null) HHGame.I.Win();
        else OnTriggerStay2D(o);
    }
}
