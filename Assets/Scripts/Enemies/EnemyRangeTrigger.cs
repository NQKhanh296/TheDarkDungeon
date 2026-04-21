using UnityEngine;
public enum RangeType
{
    Detect,
    Stop
}
public class EnemyRangeTrigger : MonoBehaviour
{
    [SerializeField] private RangeType rangeType;
    [SerializeField] private EnemyBase enemy;
    [SerializeField] private CircleCollider2D circleCollider;

    public RangeType Type => rangeType;

    private void Reset()
    {
        if (enemy == null)
            enemy = GetComponentInParent<EnemyBase>();

        if (circleCollider == null)
            circleCollider = GetComponent<CircleCollider2D>();
    }

    private void Awake()
    {
        if (enemy == null)
            enemy = GetComponentInParent<EnemyBase>();

        if (circleCollider == null)
            circleCollider = GetComponent<CircleCollider2D>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        switch (rangeType)
        {
            case RangeType.Detect:
                enemy.SetDetectedPlayer(other.transform);
                break;

            case RangeType.Stop:
                enemy.SetPlayerInStopRange(true);
                break;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        switch (rangeType)
        {
            case RangeType.Detect:
                enemy.ClearDetectedPlayer(other.transform);
                break;

            case RangeType.Stop:
                enemy.SetPlayerInStopRange(false);
                break;
        }
    }

    public void SetRadius(float radius)
    {
        if (circleCollider == null)
            circleCollider = GetComponent<CircleCollider2D>();

        if (circleCollider != null && radius > 0f)
            circleCollider.radius = radius;
    }
}
