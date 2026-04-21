using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets.Scripts
{
    [CreateAssetMenu(menuName = "Dungeon/Room Set")]
    public class RoomSet : ScriptableObject
    {
        [Header("Required")]
        public PlayerRoom playerRoomPrefab;
        public PortalRoom portalRoomPrefab;

        [Header("Optional boss")]
        public bool spawnBoss = false;
        public BossRoom bossRoomPrefab;

        [Header("Pools")]
        public EnemyRoom[] enemyRoomPrefabs;
        public ItemRoom[] itemRoomPrefabs;

        [Header("Counts")]
        public int minEnemyRooms = 3;
        public int maxEnemyRooms = 6;

        public int minItemRooms = 1;
        public int maxItemRooms = 3;
    }
}
