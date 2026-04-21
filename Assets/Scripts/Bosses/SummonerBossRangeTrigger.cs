using UnityEngine;

public enum SummonerBossRangeType
{
    Detect,
    Summon,
    Melee
}

public class SummonerBossRangeTrigger : MonoBehaviour
{
    [SerializeField] private SummonerBossRangeType rangeType;
    [SerializeField] private SummonerBoss boss;
    [SerializeField] private CircleCollider2D circleCollider;

    public SummonerBossRangeType Type => rangeType;

    private void Reset()
    {
        if (boss == null)
            boss = GetComponentInParent<SummonerBoss>();

        if (circleCollider == null)
            circleCollider = GetComponent<CircleCollider2D>();
    }

    private void Awake()
    {
        if (boss == null)
            boss = GetComponentInParent<SummonerBoss>();

        if (circleCollider == null)
            circleCollider = GetComponent<CircleCollider2D>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || boss == null)
            return;

        boss.SetRangeState(rangeType, other.transform, true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || boss == null)
            return;

        boss.SetRangeState(rangeType, other.transform, false);
    }

    public void SetRadius(float radius)
    {
        if (circleCollider == null)
            circleCollider = GetComponent<CircleCollider2D>();

        if (circleCollider != null && radius > 0f)
            circleCollider.radius = radius;
    }
}
