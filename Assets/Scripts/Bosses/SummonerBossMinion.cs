using UnityEngine;

public class SummonerBossMinion : MonoBehaviour
{
    private SummonerBoss owner;
    private bool notified;

    public void Initialize(SummonerBoss summonerBoss)
    {
        owner = summonerBoss;
        notified = false;
    }

    private void OnDestroy()
    {
        if (notified || owner == null || !Application.isPlaying)
            return;

        notified = true;
        owner.NotifyMinionDestroyed(this);
    }
}
