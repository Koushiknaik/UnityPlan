using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MonsterController : MonoBehaviour
{
    [Header("Monster Data")]
    [SerializeField] private MonsterData monsterData;

    [Header("Target")]
    [SerializeField] private Transform player;

    private Rigidbody2D rb;
    private Vector2 movement;
    private bool isChasing;

    public bool IsChasing => isChasing;
    public Transform Player => player;
    public MonsterData Data => monsterData;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (monsterData == null)
        {
            Debug.LogError("MonsterData is missing!", this);
            enabled = false;
            return;
        }
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }
    }

    private void Update()
    {
        if (player == null)
        {
            movement = Vector2.zero;
            isChasing = false;
            return;
        }

        float distance = Vector2.Distance(transform.position, player.position);

        isChasing = distance <= monsterData.detectionRange;

        if (!isChasing || distance <= monsterData.attackRange)
        {
            movement = Vector2.zero;
            return;
        }

        movement = ((Vector2)player.position - rb.position).normalized;
    }

    private void FixedUpdate()
    {
        rb.MovePosition(
            rb.position + movement * monsterData.moveSpeed * Time.fixedDeltaTime
        );
    }

    private void OnDrawGizmosSelected()
    {
        if (monsterData == null)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, monsterData.detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, monsterData.attackRange);
    }

}