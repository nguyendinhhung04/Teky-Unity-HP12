using System.Collections;
using UnityEngine;

public class Monster : MonoBehaviour
{
    [Header("Combat")]
    public float health = 100f;
    public float damage = 10f;
    public float attackCooldown = 1f;
    public float attackRange = 1.2f;
    public float contactKillTime = 2f;
    public float skillDeathDelay = 2f;

    [Header("Movement")]
    public float speed = 2f;
    public float detectionRange = 20f;
    public float stopDistance = 1.2f;

    [Header("Animation")]
    public Sprite[] walkFrames;
    public float walkFrameDuration = 0.12f;
    public bool defaultFacingLeft;

    [Header("Procedural Animation")]
    [Min(0f)] public float idleBobHeight = 0.035f;
    [Min(0f)] public float idleBreathAmount = 0.025f;
    [Min(0f)] public float idleSwayAngle = 2f;
    [Min(0f)] public float walkBobHeight = 0.075f;
    [Min(0f)] public float walkSquashAmount = 0.06f;
    [Min(0f)] public float walkSwayAngle = 4f;
    [Min(0f)] public float attackLungeDistance = 0.12f;
    [Min(0.01f)] public float attackAnimationDuration = 0.32f;
    [Min(0.01f)] public float hitFlashDuration = 0.14f;

    public GameObject target;

    private SpriteRenderer spriteRenderer;
    private SpriteRenderer rootSpriteRenderer;
    private Transform visualTransform;
    private Sprite idleSprite;
    private Color idleColor;
    private Vector3 visualBasePosition;
    private Vector3 visualBaseScale;
    private Quaternion visualBaseRotation;
    private float attackTimer;
    private float contactTimer;
    private float walkFrameTimer;
    private float attackAnimationTimer;
    private float hitFlashTimer;
    private float animationClock;
    private float deathAnimationElapsed;
    private int walkFrameIndex;
    private Vector2 attackDirection = Vector2.right;
    private bool isDyingFromPlayerSkill;

    private void Awake()
    {
        rootSpriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            if (spriteRenderer.transform == transform)
            {
                CreateAnimatedVisual();
            }

            idleSprite = spriteRenderer.sprite;
            idleColor = spriteRenderer.color;
            visualTransform = spriteRenderer.transform;
            visualBasePosition = visualTransform.localPosition;
            visualBaseScale = visualTransform.localScale;
            visualBaseRotation = visualTransform.localRotation;
        }
        animationClock = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Update()
    {
        if (isDyingFromPlayerSkill)
        {
            StopMoving();
            UpdateWalkAnimation(false);
            return;
        }

        if (health <= 0f)
        {
            gameObject.SetActive(false);
            return;
        }

        if (target == null)
        {
            FindTarget();
        }

        if (target == null)
        {
            ResetContactTimer();
            UpdateWalkAnimation(false);
            return;
        }

        Vector2 direction = (Vector2)target.transform.position - (Vector2)transform.position;
        float distance = direction.magnitude;

        if (distance > detectionRange)
        {
            ResetContactTimer();
            StopMoving();
            UpdateWalkAnimation(false);
            return;
        }

        attackTimer -= Time.deltaTime;

        if (distance <= attackRange)
        {
            contactTimer += Time.deltaTime;
            StopMoving();
            UpdateWalkAnimation(false);
            AttackTarget();

            if (contactTimer >= Mathf.Max(0f, contactKillTime))
            {
                KillTarget();
            }

            return;
        }

        ResetContactTimer();
        if (distance > stopDistance && direction.sqrMagnitude > 0.0001f)
        {
            MoveTowardsTarget(direction.normalized);
        }
        else
        {
            StopMoving();
            UpdateWalkAnimation(false);
        }
    }

    public void HitByPlayerSkill(float skillDamage)
    {
        if (isDyingFromPlayerSkill || health <= 0f || skillDamage <= 0f)
        {
            return;
        }

        health = Mathf.Max(0f, health - skillDamage);
        isDyingFromPlayerSkill = true;
        hitFlashTimer = hitFlashDuration;
        deathAnimationElapsed = 0f;
        StartCoroutine(DieAfterSkillDelay());
    }

    private IEnumerator DieAfterSkillDelay()
    {
        yield return new WaitForSeconds(Mathf.Max(0f, skillDeathDelay));
        health = 0f;
        gameObject.SetActive(false);
    }

    private void AttackTarget()
    {
        if (attackTimer > 0f || target == null)
        {
            return;
        }

        Vector2 direction = (Vector2)target.transform.position - (Vector2)transform.position;
        if (direction.sqrMagnitude > 0.0001f)
        {
            attackDirection = direction.normalized;
        }
        attackAnimationTimer = attackAnimationDuration;

        Player1 player1 = target.GetComponent<Player1>();
        if (player1 != null)
        {
            if (player1.health > 0f)
            {
                player1.TakeDamage(damage);
            }

            attackTimer = attackCooldown;
            return;
        }

        PlayerScript player = target.GetComponent<PlayerScript>();
        if (player != null && player.health > 0f)
        {
            player.health = Mathf.Max(0f, player.health - damage);
            attackTimer = attackCooldown;
        }
    }

    private void KillTarget()
    {
        if (target == null)
        {
            return;
        }

        Player1 player1 = target.GetComponent<Player1>();
        if (player1 != null)
        {
            player1.health = 0f;
            player1.ShowMonsterContactError();
            return;
        }

        PlayerScript player = target.GetComponent<PlayerScript>();
        if (player != null)
        {
            player.health = 0f;
        }
    }

    private void MoveTowardsTarget(Vector2 direction)
    {
        transform.position += (Vector3)(direction * speed * Time.deltaTime);

        if (spriteRenderer != null && Mathf.Abs(direction.x) > 0.001f)
        {
            spriteRenderer.flipX = defaultFacingLeft
                ? direction.x > 0f
                : direction.x < 0f;
        }

        UpdateWalkAnimation(true);
    }

    private void StopMoving()
    {
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
        }
    }

    private void UpdateWalkAnimation(bool isMoving)
    {
        if (spriteRenderer == null)
        {
            return;
        }

        if (walkFrames != null && walkFrames.Length > 0)
        {
            if (!isMoving)
            {
                walkFrameIndex = 0;
                walkFrameTimer = 0f;
                if (idleSprite != null)
                {
                    spriteRenderer.sprite = idleSprite;
                }
            }
            else
            {
                if (walkFrameDuration > 0f)
                {
                    walkFrameTimer += Time.deltaTime;
                    while (walkFrameTimer >= walkFrameDuration)
                    {
                        walkFrameTimer -= walkFrameDuration;
                        walkFrameIndex = (walkFrameIndex + 1) % walkFrames.Length;
                    }
                }
                spriteRenderer.sprite = walkFrames[walkFrameIndex];
            }
        }

        UpdateProceduralAnimation(isMoving);
    }

    private void UpdateProceduralAnimation(bool isMoving)
    {
        if (visualTransform == null)
        {
            return;
        }

        animationClock += Time.deltaTime;
        attackAnimationTimer = Mathf.Max(0f, attackAnimationTimer - Time.deltaTime);
        hitFlashTimer = Mathf.Max(0f, hitFlashTimer - Time.deltaTime);

        float bob = 0f;
        float scaleX = 1f;
        float scaleY = 1f;
        float angle = Mathf.Sin(animationClock * 2f) * idleSwayAngle;

        if (isMoving)
        {
            float walkPhase = animationClock * 14f;
            bob = Mathf.Abs(Mathf.Sin(walkPhase)) * walkBobHeight;
            scaleX = 1f + Mathf.Sin(walkPhase) * walkSquashAmount;
            scaleY = 1f - Mathf.Sin(walkPhase) * walkSquashAmount;
            angle = Mathf.Sin(walkPhase * 0.5f) * walkSwayAngle;
        }
        else
        {
            float breathPhase = animationClock * 3f;
            bob = Mathf.Sin(breathPhase) * idleBobHeight;
            scaleY = 1f + Mathf.Sin(breathPhase + 0.4f) * idleBreathAmount;
            scaleX = 1f - Mathf.Sin(breathPhase + 0.4f) * idleBreathAmount * 0.5f;
        }

        Vector3 attackOffset = Vector3.zero;
        if (attackAnimationTimer > 0f)
        {
            float attackProgress = 1f - attackAnimationTimer / Mathf.Max(0.01f, attackAnimationDuration);
            float attackPulse = Mathf.Sin(attackProgress * Mathf.PI);
            Vector2 localAttackDirection = transform.InverseTransformDirection(attackDirection);
            attackOffset = (Vector3)(localAttackDirection * attackLungeDistance * attackPulse);
            scaleX *= 1f + attackPulse * 0.12f;
            scaleY *= 1f - attackPulse * 0.08f;
            angle += -attackDirection.y * attackPulse * 8f;
        }

        float deathProgress = 0f;
        if (isDyingFromPlayerSkill)
        {
            deathAnimationElapsed += Time.deltaTime;
            deathProgress = Mathf.Clamp01(deathAnimationElapsed / Mathf.Max(0.01f, skillDeathDelay));
            scaleX *= 1f + deathProgress * 0.35f;
            scaleY *= 1f - deathProgress * 0.85f;
            angle += deathProgress * 35f;
            bob = 0f;
        }

        visualTransform.localPosition = visualBasePosition + Vector3.up * bob + attackOffset;
        visualTransform.localRotation = visualBaseRotation * Quaternion.Euler(0f, 0f, angle);
        visualTransform.localScale = new Vector3(
            visualBaseScale.x * scaleX,
            visualBaseScale.y * scaleY,
            visualBaseScale.z);

        if (spriteRenderer != null)
        {
            Color targetColor = idleColor;
            if (isDyingFromPlayerSkill)
            {
                targetColor = Color.Lerp(idleColor, new Color(0.75f, 0.35f, 1f, 0f), deathProgress);
            }
            if (hitFlashTimer > 0f)
            {
                float flash = hitFlashTimer / Mathf.Max(0.01f, hitFlashDuration);
                targetColor = Color.Lerp(targetColor, Color.white, flash);
            }
            spriteRenderer.color = targetColor;
        }
    }

    private void CreateAnimatedVisual()
    {
        GameObject visualObject = new GameObject("Animated Visual");
        visualObject.transform.SetParent(transform, false);

        SpriteRenderer animatedRenderer = visualObject.AddComponent<SpriteRenderer>();
        animatedRenderer.sprite = rootSpriteRenderer.sprite;
        animatedRenderer.color = rootSpriteRenderer.color;
        animatedRenderer.sharedMaterial = rootSpriteRenderer.sharedMaterial;
        animatedRenderer.sortingLayerID = rootSpriteRenderer.sortingLayerID;
        animatedRenderer.sortingOrder = rootSpriteRenderer.sortingOrder;
        animatedRenderer.flipX = rootSpriteRenderer.flipX;
        animatedRenderer.flipY = rootSpriteRenderer.flipY;
        animatedRenderer.drawMode = rootSpriteRenderer.drawMode;
        animatedRenderer.size = rootSpriteRenderer.size;
        animatedRenderer.maskInteraction = rootSpriteRenderer.maskInteraction;
        animatedRenderer.spriteSortPoint = rootSpriteRenderer.spriteSortPoint;
        rootSpriteRenderer.enabled = false;
        spriteRenderer = animatedRenderer;
    }

    private void ResetContactTimer()
    {
        contactTimer = 0f;
    }

    private void FindTarget()
    {
        Player1 player1 = FindFirstObjectByType<Player1>();
        if (player1 != null)
        {
            target = player1.gameObject;
            return;
        }

        PlayerScript player = FindFirstObjectByType<PlayerScript>();
        if (player != null)
        {
            target = player.gameObject;
        }
    }
}
