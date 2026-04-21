using Assets.Scripts;
using UnityEngine;

public class SummonerBossHealth : Health
{
    [SerializeField] private SummonerBoss boss;

    protected override void Awake()
    {
        base.Awake();

        if (boss == null)
            boss = GetComponent<SummonerBoss>();
    }

    protected override void OnDeath()
    {
        if (isDead)
            return;

        isDead = true;

        if (boss != null)
            boss.HandleDeath();
        else
            Destroy(gameObject);
    }
}
