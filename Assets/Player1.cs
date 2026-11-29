using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Player1 : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 3.5f;
    public Sprite[] runFrames;
    public float runFrameDuration = 0.08f;
    [Header("Action Sprites")]
    public Sprite[] idleFrames;
    public Sprite[] slashFrames;
    public Sprite[] shootFrames;
    public Sprite[] shieldFrames;
    public float actionFrameDuration = 0.08f;

    [Header("Combat")]
    public float health = 100f;
    public float maxHealth = 100f;
    public float slashDamage = 25f;
    public float slashRange = 1f;
    public float bowDamage = 15f;
    public float arrowSpeed = 10f;
    [Header("Dark Ball VFX")]
    public GameObject darkBallPrefab;
    public GameObject beamChargingPrefab;
    [Min(0f)] public float ultimateMuzzleForward = 0.55f;
    [Min(0f)] public float ultimateMuzzleHeight = 0.35f;
    [Range(0.05f, 1f)] public float ultimateBaseScale = 0.22f;
    [Header("Melee VFX")]
    public GameObject slashFirePrefab;
    public LayerMask damageableLayers = ~0;

    [Header("Shield")]
    [Range(0f, 1f)]
    public float shieldDamageMultiplier = 0.25f;
    public GameObject shieldImpactPrefab;

    private SpriteRenderer spriteRenderer;
    private Rigidbody2D body;
    private Sprite idleSprite;
    private Vector2 movement;
    private Vector2 facingDirection = Vector2.right;
    private int runFrameIndex;
    private float runFrameTimer;
    private bool isShielding;
    private bool isAttacking;
    private bool isSlashing;
    private float slashElapsed;
    private float slashDuration = 0.28f;
    private bool isCharging;
    private bool chargingWithMouse;
    private GameObject chargingEffect;
    private GameObject shieldEffect;
    private Vector3 spriteBaseLocalPosition;
    private Vector3 spriteBaseLocalScale;
    private float chargingElapsed;
    private Camera mainCamera;
    private float nextSlashTime;
    private float nextDarkBallTime;
    private float nextShieldTime;
    private GUIStyle healthLabelStyle;
    private bool isDead;

    private const float SlashCooldown = 0.5f;
    private const float DarkBallCooldown = 2f;
    private const float ShieldCooldown = 2f;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        body = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main;

        if (spriteRenderer != null)
        {
            idleSprite = spriteRenderer.sprite;
        }
        maxHealth = Mathf.Max(1f, maxHealth);
        health = Mathf.Clamp(health, 0f, maxHealth);
    }

    private void Update()
    {
        if (isDead || health <= 0f)
        {
            Die();
            return;
        }

        movement = new Vector2(
            (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f),
            (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f)
        ).normalized;

        if (movement.sqrMagnitude > 0f)
        {
            SetFacingDirection(movement);
        }

        if (Input.GetKeyDown(KeyCode.J) && Time.time >= nextShieldTime)
        {
            isShielding = true;
            nextShieldTime = Time.time + ShieldCooldown;
            PlayShieldImpact();
        }
        else if (Input.GetKeyUp(KeyCode.J))
        {
            isShielding = false;
        }

        UpdateRunAnimation();

        if ((Input.GetKeyDown(KeyCode.K) || Input.GetMouseButtonDown(0)) &&
            !isAttacking && !isShielding && Time.time >= nextSlashTime)
        {
            nextSlashTime = Time.time + SlashCooldown;
            SetFacingDirection(GetAimDirection());
            StartCoroutine(Slash());
        }

        if ((Input.GetKeyDown(KeyCode.L) || Input.GetMouseButtonDown(1)) &&
            !isAttacking && !isShielding && Time.time >= nextDarkBallTime)
        {
            chargingWithMouse = Input.GetMouseButtonDown(1);
            SetFacingDirection(GetAimDirection());
            StartCharging();
        }
        else if (isCharging)
        {
            SetFacingDirection(GetAimDirection());
            UpdateChargingEffect();

            if (chargingWithMouse ? Input.GetMouseButtonUp(1) : Input.GetKeyUp(KeyCode.L))
            {
                ReleaseDarkBall();
            }
        }

    }

    private void FixedUpdate()
    {
        if (isDead)
        {
            return;
        }

        Vector2 nextPosition = (Vector2)transform.position + movement * moveSpeed * Time.fixedDeltaTime;
        if (body != null)
        {
            body.MovePosition(nextPosition);
        }
        else
        {
            transform.position = nextPosition;
        }
    }

    private void LateUpdate()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (mainCamera != null)
        {
            mainCamera.transform.position = new Vector3(
                transform.position.x,
                transform.position.y,
                mainCamera.transform.position.z
            );
        }
    }

    public void TakeDamage(float damage)
    {
        if (damage <= 0f)
        {
            return;
        }

        if (isShielding)
        {
            health = Mathf.Max(0f, health - damage * shieldDamageMultiplier);
        }
        else
        {
            health = Mathf.Max(0f, health - damage);
        }

        if (health <= 0f)
        {
            Die();
        }
    }

    public void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        health = 0f;
        movement = Vector2.zero;
        isAttacking = false;
        isSlashing = false;
        isCharging = false;
        isShielding = false;

        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
        }

        if (chargingEffect != null)
        {
            Destroy(chargingEffect);
            chargingEffect = null;
        }

        if (shieldEffect != null)
        {
            Destroy(shieldEffect);
            shieldEffect = null;
        }

    }

    private void OnGUI()
    {
        if (isDead)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.75f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUIStyle gameOverStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 48,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.red }
            };
            GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height), "GAME OVER", gameOverStyle);
            return;
        }

        const float barWidth = 220f;
        const float barHeight = 24f;
        const float margin = 16f;
        float maximumHealth = Mathf.Max(1f, maxHealth);
        float healthRatio = Mathf.Clamp01(health / maximumHealth);
        Rect barRect = new Rect(margin, margin, barWidth, barHeight);
        Rect fillRect = new Rect(
            barRect.x + 2f,
            barRect.y + 2f,
            (barRect.width - 4f) * healthRatio,
            barRect.height - 4f);
        Color previousColor = GUI.color;

        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        GUI.DrawTexture(barRect, Texture2D.whiteTexture);
        GUI.color = Color.Lerp(new Color(0.8f, 0.08f, 0.08f), new Color(0.12f, 0.8f, 0.2f), healthRatio);
        GUI.DrawTexture(fillRect, Texture2D.whiteTexture);
        GUI.color = Color.white;
        if (healthLabelStyle == null)
        {
            healthLabelStyle = new GUIStyle(GUI.skin.label);
            healthLabelStyle.alignment = TextAnchor.MiddleCenter;
            healthLabelStyle.fontStyle = FontStyle.Bold;
            healthLabelStyle.normal.textColor = Color.white;
        }

        GUI.Label(
            barRect,
            "HP " + Mathf.CeilToInt(health) + " / " + Mathf.CeilToInt(maximumHealth),
            healthLabelStyle);
        GUI.color = previousColor;
    }

    private IEnumerator Slash()
    {
        isAttacking = true;
        Vector2 attackDirection = facingDirection;
        bool appliedDamage = false;

        GameObject slashEffect = null;
        if (slashFirePrefab != null)
        {
            Vector3 effectPosition = transform.position +
                (Vector3)(attackDirection * 0.72f) +
                Vector3.up * 0.05f;
            Quaternion effectRotation = Quaternion.Euler(
                0f, 0f, Mathf.Atan2(attackDirection.y, attackDirection.x) * Mathf.Rad2Deg);
            slashEffect = Instantiate(slashFirePrefab, effectPosition, effectRotation);
            slashEffect.transform.localScale = Vector3.one * 0.65f;

            ParticleSystem[] particleSystems = slashEffect.GetComponentsInChildren<ParticleSystem>(true);
            foreach (ParticleSystem particles in particleSystems)
            {
                particles.Play(true);
            }
        }

        const float duration = 0.28f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);

            if (!appliedDamage && progress >= 0.3f)
            {
                ApplyDamageInFront(slashDamage, attackDirection);
                appliedDamage = true;
            }

            if (slashEffect != null)
            {
                slashEffect.transform.position = transform.position +
                    (Vector3)(attackDirection * 0.72f) + Vector3.up * 0.05f;
            }
            yield return null;
        }

        if (slashEffect != null)
        {
            Destroy(slashEffect);
        }

        isAttacking = false;
    }

    private void StartCharging()
    {
        isCharging = true;
        isAttacking = true;
        chargingElapsed = 0f;

        if (beamChargingPrefab != null)
        {
            chargingEffect = Instantiate(
                beamChargingPrefab,
                GetUltimateMuzzlePosition(),
                GetAimRotation(facingDirection)
            );
            chargingEffect.transform.localScale = Vector3.one * 0.35f;
            UpdateChargingEffect();
        }
    }

    private void UpdateChargingEffect()
    {
        chargingElapsed += Time.deltaTime;

        if (chargingEffect != null)
        {
            chargingEffect.transform.position = GetUltimateMuzzlePosition();
            chargingEffect.transform.rotation = GetAimRotation(facingDirection);

            float pulse = 1f + Mathf.Sin(chargingElapsed * 7f) * 0.12f;
            float chargeScale = Mathf.Lerp(0.28f, 0.42f, Mathf.PingPong(chargingElapsed * 0.5f, 1f));
            chargingEffect.transform.localScale = Vector3.one * chargeScale * pulse;
        }
    }

    private void ReleaseDarkBall()
    {
        isCharging = false;
        nextDarkBallTime = Time.time + DarkBallCooldown;

        if (chargingEffect != null)
        {
            Destroy(chargingEffect);
            chargingEffect = null;
        }

        StartCoroutine(FlyDarkBall(facingDirection));
    }

    private IEnumerator FlyDarkBall(Vector2 projectileDirection)
    {
        Vector3 spawnPosition = GetUltimateMuzzlePosition(projectileDirection);
        if (darkBallPrefab == null)
        {
            Debug.LogError("Player1 requires the Dark Ball prefab to fire.", this);
            isAttacking = false;
            yield break;
        }

        GameObject orb = Instantiate(darkBallPrefab, spawnPosition, Quaternion.identity);
        orb.transform.localScale = Vector3.one * ultimateBaseScale;
        orb.transform.rotation = GetAimRotation(projectileDirection);

        Rigidbody2D darkBallBody = orb.GetComponent<Rigidbody2D>();
        if (darkBallBody == null)
        {
            Debug.LogError("The Dark Ball prefab requires a Rigidbody2D.", orb);
            Destroy(orb);
            isAttacking = false;
            yield break;
        }

        darkBallBody.bodyType = RigidbodyType2D.Kinematic;
        darkBallBody.gravityScale = 0f;
        darkBallBody.linearVelocity = Vector2.zero;

        TealFalconEnemySeries.BeamShot beamShot =
            orb.GetComponent<TealFalconEnemySeries.BeamShot>();
        if (beamShot != null)
        {
            beamShot.enabled = false;
        }

        Collider2D projectileCollider = orb.GetComponent<Collider2D>();
        if (projectileCollider != null)
        {
            projectileCollider.enabled = false;
        }

        const float maxFlightTime = 2f;
        float elapsed = 0f;
        while (elapsed < maxFlightTime)
        {
            float pulse = 1f + Mathf.Sin(elapsed * 12f) * 0.06f;
            orb.transform.localScale = Vector3.one * ultimateBaseScale * pulse;
            orb.transform.Rotate(0f, 0f, 180f * Time.deltaTime);

            float step = arrowSpeed * Time.deltaTime;
            RaycastHit2D[] hits = Physics2D.CircleCastAll(
                orb.transform.position,
                Mathf.Max(0.05f, ultimateBaseScale),
                projectileDirection,
                step,
                damageableLayers);
            System.Array.Sort(hits, (first, second) => first.distance.CompareTo(second.distance));
            foreach (RaycastHit2D hit in hits)
            {
                if (hit.transform.root == transform.root)
                {
                    continue;
                }

                ApplyDamage(hit.collider, bowDamage);

                Destroy(orb);
                isAttacking = false;
                yield break;
            }

            orb.transform.position += (Vector3)(projectileDirection * step);
            elapsed += Time.deltaTime;
            yield return null;
        }

        Destroy(orb);
        isAttacking = false;
    }

    private void ApplyDamageInFront(float damage, Vector2 attackDirection)
    {
        if (damage <= 0f || slashRange <= 0f)
        {
            return;
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position, slashRange, damageableLayers);

        HashSet<int> damagedTargets = new HashSet<int>();
        foreach (Collider2D hit in hits)
        {
            if (hit.transform.root == transform.root)
            {
                continue;
            }

            Vector2 toTarget = (Vector2)hit.bounds.center - (Vector2)transform.position;
            if (toTarget.sqrMagnitude > slashRange * slashRange ||
                Vector2.Dot(attackDirection, toTarget.normalized) < 0.25f)
            {
                continue;
            }

            int targetId = hit.transform.root.gameObject.GetInstanceID();
            if (damagedTargets.Add(targetId))
            {
                ApplyDamage(hit, damage);
            }
        }
    }

    private static bool ApplyDamage(Collider2D hit, float damage)
    {
        if (hit == null || damage <= 0f)
        {
            return false;
        }

        Monster monster = hit.GetComponentInParent<Monster>();
        if (monster != null)
        {
            monster.HitByPlayerSkill(damage);
            return true;
        }

        Enemy enemy = hit.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            enemy.health -= damage;
            if (enemy.health <= 0f)
            {
                enemy.Die();
            }

            return true;
        }

        return false;
    }

    private void UpdateRunAnimation()
    {
        if (spriteRenderer == null || runFrames == null || runFrames.Length == 0)
        {
            return;
        }

        if (movement.sqrMagnitude == 0f || isAttacking)
        {
            runFrameIndex = 0;
            runFrameTimer = 0f;
            spriteRenderer.sprite = idleSprite;
            return;
        }

        runFrameTimer += Time.deltaTime;
        if (runFrameDuration > 0f && runFrameTimer >= runFrameDuration)
        {
            runFrameTimer %= runFrameDuration;
            runFrameIndex = (runFrameIndex + 1) % runFrames.Length;
        }

        spriteRenderer.sprite = runFrames[runFrameIndex];
    }

    private void PlayShieldImpact()
    {
        if (shieldImpactPrefab == null)
        {
            Debug.LogError("Player1 requires the Multiple Impact prefab for the shield effect.", this);
            return;
        }

        Instantiate(shieldImpactPrefab, transform.position, Quaternion.identity);
    }

    private Vector2 GetAimDirection()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (mainCamera == null)
        {
            return facingDirection;
        }

        Vector3 mousePosition = Input.mousePosition;
        mousePosition.z = Mathf.Abs(mainCamera.transform.position.z - transform.position.z);
        Vector3 mouseWorldPosition = mainCamera.ScreenToWorldPoint(mousePosition);
        Vector2 direction = (Vector2)(mouseWorldPosition - transform.position);
        return direction.sqrMagnitude > 0.0001f ? direction.normalized : facingDirection;
    }

    private void SetFacingDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        facingDirection = direction.normalized;
        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = facingDirection.x < 0f;
        }
    }

    private Vector3 GetUltimateMuzzlePosition()
    {
        return GetUltimateMuzzlePosition(facingDirection);
    }

    private Vector3 GetUltimateMuzzlePosition(Vector2 direction)
    {
        direction = direction.sqrMagnitude > 0.0001f
            ? direction.normalized
            : Vector2.right;

        return transform.position +
            (Vector3)(direction * ultimateMuzzleForward) +
            Vector3.up * ultimateMuzzleHeight;
    }

    private static Quaternion GetAimRotation(Vector2 direction)
    {
        direction = direction.sqrMagnitude > 0.0001f
            ? direction.normalized
            : Vector2.right;

        return Quaternion.Euler(
            0f,
            0f,
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

}
