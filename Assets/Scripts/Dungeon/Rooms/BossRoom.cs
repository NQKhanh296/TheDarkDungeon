using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets.Scripts
{
    public class BossRoom : RoomBase
    {
        public static event Action<BossRoom, bool> PlayerPresenceChanged;

        private bool playerInside;
        private int bossInsideCount;
        private int bossLayer = -1;

        public bool PlayerInside => playerInside;

        private void Awake()
        {
            bossLayer = LayerMask.NameToLayer("Boss");
        }

        private void Start()
        {
            RefreshBossCountFromChildren();
            RefreshLockState();
        }

        private void Update()
        {
            int currentBossCount = CountBossChildren();
            if (currentBossCount == bossInsideCount)
                return;

            bossInsideCount = currentBossCount;
            RefreshLockState();
        }

        public void SetPlayerInside(bool inside)
        {
            playerInside = inside;
            RefreshLockState();
            PlayerPresenceChanged?.Invoke(this, inside);
        }

        public void SetBossInsideCount(int count)
        {
            bossInsideCount = Mathf.Max(count, CountBossChildren());
            RefreshLockState();
        }

        public Health GetBossHealth()
        {
            Health[] healthComponents = GetComponentsInChildren<Health>(true);
            for (int i = 0; i < healthComponents.Length; i++)
            {
                Health health = healthComponents[i];
                if (health == null)
                    continue;

                if (bossLayer != -1 && health.gameObject.layer != bossLayer)
                    continue;

                if (health.IsDead)
                    continue;

                return health;
            }

            return null;
        }

        private void RefreshLockState()
        {
            if (playerInside && bossInsideCount > 0) LockRoom();
            else UnlockRoom();
        }

        private void RefreshBossCountFromChildren()
        {
            bossInsideCount = CountBossChildren();
        }

        private int CountBossChildren()
        {
            if (bossLayer == -1)
                bossLayer = LayerMask.NameToLayer("Boss");

            int count = 0;
            Health[] healthComponents = GetComponentsInChildren<Health>(true);
            for (int i = 0; i < healthComponents.Length; i++)
            {
                Health health = healthComponents[i];
                if (health == null)
                    continue;

                if (bossLayer != -1 && health.gameObject.layer != bossLayer)
                    continue;

                if (!health.gameObject.activeInHierarchy || health.IsDead)
                    continue;

                count++;
            }

            return count;
        }

        public override void LockRoom()
        {
            foreach (DoorDir dir in System.Enum.GetValues(typeof(DoorDir)))
            {
                var door = DoorObject(dir);
                var wall = WallObject(dir);
                if (!wall) continue;

                bool isOpen = door && door.activeSelf;
                if (isOpen) wall.SetActive(true);
            }
        }

        public override void UnlockRoom()
        {
            foreach (DoorDir dir in System.Enum.GetValues(typeof(DoorDir)))
            {
                var door = DoorObject(dir);
                var wall = WallObject(dir);
                if (!wall) continue;

                bool isOpen = door && door.activeSelf;
                if (isOpen) wall.SetActive(false);
            }
        }
    }
}
