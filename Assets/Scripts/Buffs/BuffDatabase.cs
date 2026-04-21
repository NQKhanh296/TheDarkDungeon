using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets.Scripts.Buffs
{
    public class BuffDatabase : MonoBehaviour
    {
        public static BuffDatabase Instance { get; private set; }

        [Header("All Available Buffs")]
        [SerializeField] private List<BuffDefinition> availableBuffs = new();

        public IReadOnlyList<BuffDefinition> AvailableBuffs => availableBuffs;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public List<BuffDefinition> GetRandomBuffChoices(int amount)
        {
            List<BuffDefinition> result = new();
            if (availableBuffs.Count == 0 || amount <= 0)
                return result;

            List<BuffDefinition> pool = new(availableBuffs);

            int count = Mathf.Min(amount, pool.Count);

            for (int i = 0; i < count; i++)
            {
                int randomIndex = UnityEngine.Random.Range(0, pool.Count);
                result.Add(pool[randomIndex]);
                pool.RemoveAt(randomIndex);
            }

            return result;
        }
    }
}
