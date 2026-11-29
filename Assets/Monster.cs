using System.Collections;
using UnityEngine;

public class Monster : MonoBehaviour
{
    [Header("Combat")]
    public float health = 100f;
    public float damage = 10f;
    public float attackCooldown = 1f;
    public float attackRange = 1.2f;
    public float contactKillTime = 3f;
    public float skillDeathDelay = 2f;

    [Header("Movement")]
    public float speed = 2f;
    public float detectionRange = 20f;
    public float stopDistance = 1.2f;

    [Header("Animation")]
    public Sprite[] walkFrames;
    public float walkFrameDuration = 0.12f;
    public bool defaultFacingLeft;

    public GameObject target;

    private SpriteRenderer spriteRenderer;
    private Sprite idleSprite;
    private float attackTimer;
    private float contactTimer;
    private float walkFrameTimer;
    private int walkFrameIndex;
    private bool isDyingFromPlayerSkill;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            idleSprite = spriteRenderer.sprite;
        }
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
        if (spriteRenderer == null || walkFrames == null || walkFrames.Length == 0)
        {
            return;
        }

        if (!isMoving)
        {
            walkFrameIndex = 0;
            walkFrameTimer = 0f;
            if (idleSprite != null)
            {
                spriteRenderer.sprite = idleSprite;
            }

            return;
        }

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
