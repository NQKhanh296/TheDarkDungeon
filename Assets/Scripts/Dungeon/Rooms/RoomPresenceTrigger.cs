using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets.Scripts
{
    public class RoomPresenceTrigger: MonoBehaviour
    {
        [Header("Target room (auto-find if empty)")]
        [SerializeField] private EnemyRoom enemyRoom;
        [SerializeField] private BossRoom bossRoom;

        [Header("Layers")]
        [SerializeField] private LayerMask playerLayer;
        [SerializeField] private LayerMask enemyLayer;
        [SerializeField] private LayerMask bossLayer;

        private int enemyCount;
        private int bossCount;

        private void Awake()
        {
            // auto-find on parent
            if (!enemyRoom) enemyRoom = GetComponentInParent<EnemyRoom>();
            if (!bossRoom) bossRoom = GetComponentInParent<BossRoom>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsInLayerMask(other.gameObject, playerLayer))
            {
                enemyRoom?.SetPlayerInside(true);
                bossRoom?.SetPlayerInside(true);
            }

            if (enemyRoom && IsInLayerMask(other.gameObject, enemyLayer))
            {
                enemyCount++;
                enemyRoom.SetEnemyInsideCount(enemyCount);
            }

            if (bossRoom && IsInLayerMask(other.gameObject, bossLayer))
            {
                bossCount++;
                bossRoom.SetBossInsideCount(bossCount);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (IsInLayerMask(other.gameObject, playerLayer))
            {
                enemyRoom?.SetPlayerInside(false);
                bossRoom?.SetPlayerInside(false);
            }

            if (enemyRoom && IsInLayerMask(other.gameObject, enemyLayer))
            {
                enemyCount = Mathf.Max(0, enemyCount - 1);
                enemyRoom.SetEnemyInsideCount(enemyCount);
            }

            if (bossRoom && IsInLayerMask(other.gameObject, bossLayer))
            {
                bossCount = Mathf.Max(0, bossCount - 1);
                bossRoom.SetBossInsideCount(bossCount);
            }
        }

        private bool IsInLayerMask(GameObject obj, LayerMask mask)
        {
            return (mask.value & (1 << obj.layer)) != 0;
        }
    }
}
