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
    [Header("Jump Animation")]
    public KeyCode jumpKey = KeyCode.Space;
    [Min(0.01f)] public float jumpAnimationDuration = 0.42f;
    [Min(0f)] public float jumpHeight = 0.3f;
    [Range(0f, 0.3f)] public float jumpStretchAmount = 0.12f;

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

    [Header("Rapid Fire")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public KeyCode keyBind = KeyCode.Mouse0;
    public float bulletSpeed = 10f;
    public float bulletDamage = 10f;
    public float fireCooldown = 0.2f;
    public float bulletLifeTime = 3f;
    public int bulletPerFire = 1;
    public float spreadAngle = 15f;
    public float bulletAngleOffset = 0f;
    public int turnPerFire = 1;
    public float timeBetweenTurns = 0.1f;

    [Header("Shield")]
    [Range(0f, 1f)]
    public float shieldDamageMultiplier = 0.25f;
    public GameObject shieldImpactPrefab;
    [Min(0f)] public float shieldImpactDamage = 25f;
    [Min(0f)] public float shieldImpactRange = 1.5f;

    private SpriteRenderer spriteRenderer;
    private SpriteRenderer animationSourceRenderer;
    private Transform visualTransform;
    private Animator characterAnimator;
    private Rigidbody2D body;
    private Sprite idleSprite;
    private Vector2 movement;
    private Vector2 facingDirection = Vector2.right;
    private Sprite[] activeFrameSequence;
    private int animationFrameIndex;
    private float animationFrameTimer;
    private int animatorStateHash;
    private bool animatorDrivesSprite;
    private bool isJumping;
    private float jumpElapsed;
    private bool isShielding;
    private bool isGroundPunching;
    private float groundPunchElapsed;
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
    private Quaternion spriteBaseLocalRotation;
    private float chargingElapsed;
    private Camera mainCamera;
    private float nextSlashTime;
    private float nextDarkBallTime;
    private float nextShieldTime;
    private GUIStyle healthLabelStyle;
    private bool isDead;
    private bool showMonsterContactError;
    private float nextFireTime;
    private bool isFiring;
    public Vector3 mouse;
    public Vector3 player;

    private const float SlashCooldown = 0.5f;
    private const float DarkBallCooldown = 2f;
    private const float ShieldCooldown = 2f;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
        animationSourceRenderer = spriteRenderer;
        characterAnimator = GetComponent<Animator>();
        if (characterAnimator == null)
        {
            characterAnimator = GetComponentInChildren<Animator>();
        }
        body = GetComponent<Rigidbody2D>();
        mainCamera = Camera.main;

        if (spriteRenderer != null)
        {
            idleSprite = spriteRenderer.sprite;
            if (spriteRenderer.transform == transform)
            {
                CreateAnimatedVisual();
            }

            visualTransform = spriteRenderer.transform;
            spriteBaseLocalPosition = visualTransform.localPosition;
            spriteBaseLocalScale = visualTransform.localScale;
            spriteBaseLocalRotation = visualTransform.localRotation;
        }
        maxHealth = Mathf.Max(1f, maxHealth);
        health = Mathf.Clamp(health, 0f, maxHealth);
        if (firePoint == null)
        {
            Transform point = transform.Find("FirePoint");
            firePoint = point != null ? point : transform;
        }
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

        if (Input.GetKeyDown(KeyCode.J) &&
            !isAttacking && !isJumping && Time.time >= nextShieldTime)
        {
            isShielding = true;
            nextShieldTime = Time.time + ShieldCooldown;
            StartCoroutine(GroundPunch());
        }
        else if (Input.GetKeyUp(KeyCode.J))
        {
            isShielding = false;
        }

        if (Input.GetKeyDown(jumpKey) && !isJumping && !isAttacking && !isShielding)
        {
            StartCoroutine(JumpAnimation());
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

        if (Input.GetKey(keyBind) && !isFiring && !isDead && Time.time >= nextFireTime)
        {
            if (bulletPrefab == null)
            {
                Debug.LogError("Player1 requires a bullet prefab to fire.", this);
                return;
            }

            if (bulletPrefab.GetComponent<Rigidbody2D>() == null)
            {
                Debug.LogError("Bullet prefab requires a Rigidbody2D.", bulletPrefab);
                return;
            }

            StartCoroutine(FireRoutine());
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
        if (animatorDrivesSprite &&
            animationSourceRenderer != null &&
            spriteRenderer != animationSourceRenderer)
        {
            spriteRenderer.sprite = animationSourceRenderer.sprite;
        }

        UpdateJumpVisual();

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
        isGroundPunching = false;
        isCharging = false;
        isShielding = false;
        isJumping = false;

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

    public void ShowMonsterContactError()
    {
        showMonsterContactError = true;
    }

    private void OnGUI()
    {
        if (isDead)
        {
            if (showMonsterContactError)
            {
                DrawDeathErrorEffect();
            }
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

    private void DrawDeathErrorEffect()
    {
        Color previousColor = GUI.color;
        float time = Time.unscaledTime;
        Rect screenRect = new Rect(0f, 0f, Screen.width, Screen.height);
        float flicker = Mathf.PerlinNoise(time * 16f, 2.7f);

        GUI.color = new Color(0.005f, 0.002f, 0.006f, 0.94f);
        GUI.DrawTexture(screenRect, Texture2D.whiteTexture);

        GUI.color = new Color(0.22f, 0.005f, 0.018f, Mathf.Lerp(0.03f, 0.22f, flicker));
        GUI.DrawTexture(screenRect, Texture2D.whiteTexture);

        for (int i = 0; i < 16; i++)
        {
            float bandNoise = Mathf.PerlinNoise(i * 0.37f, time * 24f);
            if (bandNoise < 0.58f)
            {
                continue;
            }

            float y = Mathf.Repeat(
                i * (Screen.height / 16f) + Mathf.Sin(time * 38f + i * 2.1f) * 22f,
                Mathf.Max(1f, Screen.height));
            float x = Mathf.Sin(time * 31f + i * 4.7f) * Screen.width * 0.025f;
            float width = Screen.width * Mathf.Lerp(0.2f, 1f, bandNoise);
            float height = Mathf.Lerp(2f, 10f, bandNoise);

            GUI.color = new Color(0.9f, 0.015f, 0.04f, Mathf.Lerp(0.12f, 0.55f, bandNoise));
            GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
        }

        GUI.color = previousColor;
    }

    private void OnDisable()
    {
        isFiring = false;
    }

    private IEnumerator FireRoutine()
    {
        isFiring = true;

        int turns = Mathf.Max(1, turnPerFire);
        for (int turn = 0; turn < turns; turn++)
        {
            Fire(GetMouseDirection());

            if (turn < turns - 1)
            {
                yield return new WaitForSeconds(timeBetweenTurns);
            }
        }

        isFiring = false;
        nextFireTime = Time.time + fireCooldown;
    }

    private Vector2 GetMouseDirection()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        Vector3 muzzlePosition = firePoint != null ? firePoint.position : transform.position;
        Vector3 mouseWorldPosition = mainCamera != null
            ? mainCamera.ScreenToWorldPoint(Input.mousePosition)
            : muzzlePosition;
        mouseWorldPosition.z = 0f;

        player = muzzlePosition;
        mouse = mouseWorldPosition;

        Vector2 direction = (Vector2)(mouseWorldPosition - muzzlePosition);
        return direction.sqrMagnitude > 0.0001f ? direction.normalized : facingDirection;
    }

    private void Fire(Vector2 direction)
    {
        if (bulletPrefab == null || firePoint == null)
        {
            return;
        }

        int count = Mathf.Max(1, bulletPerFire);
        float startAngle = -spreadAngle * (count - 1) / 2f;

        for (int i = 0; i < count; i++)
        {
            float angle = startAngle + spreadAngle * i;
            Vector2 bulletDirection = Quaternion.Euler(0f, 0f, angle) * direction;
            float rotation = Mathf.Atan2(bulletDirection.y, bulletDirection.x) * Mathf.Rad2Deg + bulletAngleOffset;

            GameObject bulletObject = Instantiate(
                bulletPrefab,
                firePoint.position,
                Quaternion.Euler(0f, 0f, rotation));

            PlayerBullet bullet = bulletObject.GetComponent<PlayerBullet>();
            if (bullet == null)
            {
                bullet = bulletObject.AddComponent<PlayerBullet>();
            }
            bullet.damage = bulletDamage;

            Collider2D bulletCollider = bulletObject.GetComponent<Collider2D>();
            if (bulletCollider != null)
            {
                foreach (Collider2D playerCollider in GetComponentsInChildren<Collider2D>())
                {
                    Physics2D.IgnoreCollision(bulletCollider, playerCollider);
                }
            }

            Rigidbody2D bulletBody = bulletObject.GetComponent<Rigidbody2D>();
            if (bulletBody != null)
            {
                bulletBody.linearVelocity = bulletDirection * bulletSpeed;
            }

            Destroy(bulletObject, bulletLifeTime);
        }
    }

    private IEnumerator Slash()
    {
        isAttacking = true;
        isSlashing = true;
        Vector2 attackDirection = facingDirection;
        bool appliedDamage = false;

        GameObject slashEffect = null;
        if (slashFirePrefab != null)
        {
            Vector3 effectPosition = transform.position +
                (Vector3)(attackDirection * 0.72f) +
                Vector3.up * 0.3f;
            float facingSign = facingDirection.x < 0f ? -1f : 1f;
            Quaternion effectRotation = Quaternion.Euler(
                0f, 0f, -42f * facingSign);
            slashEffect = Instantiate(slashFirePrefab, effectPosition, effectRotation);
            slashEffect.transform.localScale = Vector3.one * 0.65f;

            ParticleSystem[] particleSystems = slashEffect.GetComponentsInChildren<ParticleSystem>(true);
            foreach (ParticleSystem particles in particleSystems)
            {
                particles.Play(true);
            }
        }

        float elapsed = 0f;
        while (elapsed < slashDuration)
        {
            elapsed += Time.deltaTime;
            slashElapsed = elapsed;
            float progress = Mathf.Clamp01(elapsed / slashDuration);

            if (!appliedDamage && progress >= 0.58f)
            {
                ApplyDamageInFront(slashDamage, attackDirection);
                appliedDamage = true;
            }

            if (slashEffect != null)
            {
                slashEffect.transform.position = transform.position +
                    (Vector3)(attackDirection * 0.72f) + Vector3.up * 0.3f;
            }
            yield return null;
        }

        if (slashEffect != null)
        {
            Destroy(slashEffect);
        }

        isAttacking = false;
        isSlashing = false;
        slashElapsed = 0f;
    }

    private IEnumerator GroundPunch()
    {
        isAttacking = true;
        isGroundPunching = true;
        groundPunchElapsed = 0f;

        const float duration = 0.42f;
        const float impactTime = 0.55f;
        bool appliedDamage = false;

        while (!isDead && groundPunchElapsed < duration)
        {
            groundPunchElapsed += Time.deltaTime;
            if (!appliedDamage && groundPunchElapsed >= duration * impactTime)
            {
                PlayShieldImpact();
                appliedDamage = true;
            }

            yield return null;
        }

        isGroundPunching = false;
        groundPunchElapsed = 0f;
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
            if (toTarget.sqrMagnitude > 0.0001f &&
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

    private void ApplyDamageAround(float damage, float range)
    {
        if (damage <= 0f || range <= 0f)
        {
            return;
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position, range, damageableLayers);
        HashSet<int> damagedTargets = new HashSet<int>();

        foreach (Collider2D hit in hits)
        {
            if (hit.transform.root == transform.root)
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
        if (spriteRenderer == null)
        {
            return;
        }

        bool isMoving = movement.sqrMagnitude > 0.0001f;

        if (isCharging || (isAttacking && !isSlashing && !isGroundPunching))
        {
            if (shootFrames != null && shootFrames.Length > 0)
            {
                PlaySpriteFrames(shootFrames, actionFrameDuration);
            }
            else if (!PlayAnimatorState("Use"))
            {
                SetIdleSprite();
            }
            return;
        }

        if (isSlashing)
        {
            if (slashFrames != null && slashFrames.Length > 0)
            {
                PlaySpriteFrames(slashFrames, actionFrameDuration);
            }
            else if (!PlayAnimatorState("OverheadSlash") &&
                !PlayAnimatorState("SlashDown") &&
                !PlayAnimatorState("Slash") &&
                !PlayAnimatorState("Attack") &&
                !PlayAnimatorState("Use"))
            {
                SetIdleSprite();
            }
            return;
        }

        if (isGroundPunching)
        {
            if (!PlayAnimatorState("PunchDown") &&
                !PlayAnimatorState("GroundPunch") &&
                !PlayAnimatorState("Punch") &&
                !PlayAnimatorState("Use"))
            {
                SetIdleSprite();
            }
            return;
        }

        if (isShielding)
        {
            if (shieldFrames != null && shieldFrames.Length > 0)
            {
                PlaySpriteFrames(shieldFrames, actionFrameDuration);
            }
            else if (!PlayAnimatorState("Shield"))
            {
                SetIdleSprite();
            }
            return;
        }

        if (isJumping)
        {
            if (isMoving && runFrames != null && runFrames.Length > 0)
            {
                PlaySpriteFrames(runFrames, runFrameDuration);
            }
            else if (!PlayAnimatorState("Jump") &&
                !(isMoving ? PlayMovementAnimator() : PlayAnimatorState("Idle")))
            {
                SetIdleSprite();
            }
            return;
        }

        if (isMoving)
        {
            if (runFrames != null && runFrames.Length > 0)
            {
                PlaySpriteFrames(runFrames, runFrameDuration);
            }
            else if (!PlayMovementAnimator())
            {
                SetIdleSprite();
            }
            return;
        }

        if (idleFrames != null && idleFrames.Length > 0)
        {
            PlaySpriteFrames(idleFrames, actionFrameDuration);
        }
        else if (!PlayAnimatorState("Idle"))
        {
            SetIdleSprite();
        }
    }

    private bool PlayMovementAnimator()
    {
        return PlayAnimatorState("Move") ||
            PlayAnimatorState("Run") ||
            PlayAnimatorState("Walk");
    }

    private bool PlayAnimatorState(string stateName)
    {
        if (characterAnimator == null || characterAnimator.runtimeAnimatorController == null)
        {
            animatorDrivesSprite = false;
            return false;
        }

        int stateHash = Animator.StringToHash("Base Layer." + stateName);
        if (!characterAnimator.HasState(0, stateHash))
        {
            stateHash = Animator.StringToHash(stateName);
            if (!characterAnimator.HasState(0, stateHash))
            {
                string prefixedStateName = "Hero_" + stateName;
                stateHash = Animator.StringToHash("Base Layer." + prefixedStateName);
                if (!characterAnimator.HasState(0, stateHash))
                {
                    stateHash = Animator.StringToHash(prefixedStateName);
                    if (!characterAnimator.HasState(0, stateHash))
                    {
                        animatorDrivesSprite = false;
                        return false;
                    }
                }
            }
        }

        AnimatorStateInfo currentState = characterAnimator.GetCurrentAnimatorStateInfo(0);
        bool isMovementState = stateName == "Move" || stateName == "Run" || stateName == "Walk";
        bool shouldRestart = animatorStateHash != stateHash ||
            (isMovementState && !currentState.loop && currentState.normalizedTime >= 1f);
        if (shouldRestart)
        {
            characterAnimator.Play(stateHash, 0, 0f);
            animatorStateHash = stateHash;
        }

        animatorDrivesSprite = animationSourceRenderer != null &&
            spriteRenderer != animationSourceRenderer;
        return true;
    }

    private void PlaySpriteFrames(Sprite[] frames, float frameDuration)
    {
        animatorDrivesSprite = false;
        if (activeFrameSequence != frames)
        {
            activeFrameSequence = frames;
            animationFrameIndex = 0;
            animationFrameTimer = 0f;
        }

        if (frameDuration > 0f)
        {
            animationFrameTimer += Time.deltaTime;
            while (animationFrameTimer >= frameDuration)
            {
                animationFrameTimer -= frameDuration;
                animationFrameIndex = (animationFrameIndex + 1) % frames.Length;
            }
        }

        spriteRenderer.sprite = frames[animationFrameIndex];
    }

    private void SetIdleSprite()
    {
        animatorDrivesSprite = false;
        activeFrameSequence = null;
        if (idleSprite != null)
        {
            spriteRenderer.sprite = idleSprite;
        }
    }

    private void CreateAnimatedVisual()
    {
        GameObject visualObject = new GameObject("Animated Visual");
        visualObject.transform.SetParent(transform, false);

        SpriteRenderer animatedRenderer = visualObject.AddComponent<SpriteRenderer>();
        animatedRenderer.sprite = animationSourceRenderer.sprite;
        animatedRenderer.color = animationSourceRenderer.color;
        animatedRenderer.sharedMaterial = animationSourceRenderer.sharedMaterial;
        animatedRenderer.sortingLayerID = animationSourceRenderer.sortingLayerID;
        animatedRenderer.sortingOrder = animationSourceRenderer.sortingOrder;
        animatedRenderer.flipX = animationSourceRenderer.flipX;
        animatedRenderer.flipY = animationSourceRenderer.flipY;
        animatedRenderer.drawMode = animationSourceRenderer.drawMode;
        animatedRenderer.size = animationSourceRenderer.size;
        animatedRenderer.maskInteraction = animationSourceRenderer.maskInteraction;
        animatedRenderer.spriteSortPoint = animationSourceRenderer.spriteSortPoint;

        animationSourceRenderer.enabled = false;
        spriteRenderer = animatedRenderer;
    }

    private IEnumerator JumpAnimation()
    {
        isJumping = true;
        jumpElapsed = 0f;

        while (!isDead && jumpElapsed < jumpAnimationDuration)
        {
            jumpElapsed += Time.deltaTime;
            yield return null;
        }

        isJumping = false;
        jumpElapsed = 0f;
    }

    private void UpdateJumpVisual()
    {
        if (visualTransform == null)
        {
            return;
        }

        float progress = isJumping
            ? Mathf.Clamp01(jumpElapsed / Mathf.Max(0.01f, jumpAnimationDuration))
            : 0f;
        float hop = Mathf.Sin(progress * Mathf.PI);
        float stretch = hop * jumpStretchAmount;
        float actionDip = 0f;
        float actionSquash = 0f;
        float actionRotation = 0f;

        if (isGroundPunching)
        {
            float punchProgress = Mathf.Clamp01(groundPunchElapsed / 0.42f);
            float punchImpact = Mathf.Sin(punchProgress * Mathf.PI);
            float facingSign = facingDirection.x < 0f ? -1f : 1f;
            actionDip = punchImpact * 0.12f;
            actionSquash = punchImpact * 0.1f;
            actionRotation = -facingSign * punchImpact * 16f;
        }
        else if (isSlashing)
        {
            float slashProgress = Mathf.Clamp01(slashElapsed / Mathf.Max(0.01f, slashDuration));
            float facingSign = facingDirection.x < 0f ? -1f : 1f;
            if (slashProgress < 0.72f)
            {
                actionRotation = Mathf.Lerp(
                    38f, -42f, Mathf.SmoothStep(0f, 1f, slashProgress / 0.72f));
            }
            else
            {
                actionRotation = Mathf.Lerp(-42f, 0f, (slashProgress - 0.72f) / 0.28f);
            }

            actionRotation *= facingSign;
            actionSquash = Mathf.Sin(slashProgress * Mathf.PI) * 0.05f;
        }

        visualTransform.localPosition = spriteBaseLocalPosition +
            Vector3.up * (hop * jumpHeight - actionDip);
        visualTransform.localScale = new Vector3(
            spriteBaseLocalScale.x * (1f - stretch * 0.35f + actionSquash * 0.35f),
            spriteBaseLocalScale.y * (1f + stretch - actionSquash),
            spriteBaseLocalScale.z);
        visualTransform.localRotation =
            spriteBaseLocalRotation * Quaternion.Euler(0f, 0f, actionRotation);
    }

    private void PlayShieldImpact()
    {
        ApplyDamageAround(shieldImpactDamage, shieldImpactRange);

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
