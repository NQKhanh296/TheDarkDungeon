using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets.Scripts.Buffs
{
    public class RunManager : MonoBehaviour
    {
        public static RunManager Instance { get; private set; }

        [Header("Run Progress")]
        [SerializeField] private int totalLevels = 3;

        private int currentLevel = 1;
        private readonly List<BuffDefinition> collectedBuffs = new();

        public int CurrentLevel => currentLevel;
        public int TotalLevels => totalLevels;
        public bool IsLastLevel => currentLevel >= totalLevels;

        public IReadOnlyList<BuffDefinition> CollectedBuffs => collectedBuffs;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void SetTotalLevels(int value)
        {
            totalLevels = Mathf.Max(1, value);
        }

        public void StartNewRun(int levels)
        {
            totalLevels = Mathf.Max(1, levels);
            currentLevel = 1;
            collectedBuffs.Clear();
        }

        public void StartRunAtLevel(int levels, int startLevel)
        {
            totalLevels = Mathf.Max(1, levels);
            currentLevel = Mathf.Clamp(startLevel, 1, totalLevels);
            collectedBuffs.Clear();
        }

        public void AdvanceLevel()
        {
            currentLevel++;
        }

        public void AddBuff(BuffDefinition buff)
        {
            if (buff == null)
                return;

            collectedBuffs.Add(buff);
        }

        public float GetTotalBuffValue(BuffType type)
        {
            float total = 0f;

            for (int i = 0; i < collectedBuffs.Count; i++)
            {
                if (collectedBuffs[i].type == type)
                    total += collectedBuffs[i].value;
            }

            return total;
        }
    }
}
