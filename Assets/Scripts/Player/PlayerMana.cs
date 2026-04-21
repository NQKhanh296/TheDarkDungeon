using Assets.Scripts.Buffs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets.Scripts.Player
{
    public class PlayerMana: MonoBehaviour
    {
        [Header("Mana")]
        [SerializeField] private int maxMana = 100;
        [SerializeField] private float manaRegenPerSecond = 8f;
        [SerializeField] private float manaPotionRegenBonusPerUse = 5f;
        [SerializeField] private float maxManaPotionRegenBonus = 30f;

        private float currentMana;
        private float manaPotionRegenBonus;

        public int MaxMana => maxMana;
        public float CurrentMana => currentMana;
        public bool IsFull => currentMana >= maxMana;
        public float ManaPotionRegenBonus => manaPotionRegenBonus;

        private void Awake()
        {
            currentMana = maxMana;
        }

        private void Update()
        {
            RegenerateMana();
        }

        private void RegenerateMana()
        {
            if (currentMana >= maxMana)
                return;

            currentMana += GetFinalManaRegen() * Time.deltaTime;
            currentMana = Mathf.Clamp(currentMana, 0f, maxMana);
        }

        public float GetFinalManaRegen()
        {
            float bonusManaRegen = 0f;

            if (RunManager.Instance != null)
                bonusManaRegen = RunManager.Instance.GetTotalBuffValue(BuffType.ManaRegen);

            return manaRegenPerSecond + bonusManaRegen + manaPotionRegenBonus;
        }

        public bool HasEnoughMana(int amount)
        {
            return currentMana >= amount;
        }

        public bool TrySpendMana(int amount)
        {
            if (amount <= 0)
                return true;

            if (currentMana < amount)
                return false;

            currentMana -= amount;
            currentMana = Mathf.Clamp(currentMana, 0f, maxMana);
            return true;
        }

        public void RestoreMana(float amount)
        {
            if (amount <= 0f)
                return;

            currentMana += amount;
            currentMana = Mathf.Clamp(currentMana, 0f, maxMana);
        }

        public void ApplyManaPotionBonus()
        {
            manaPotionRegenBonus += Mathf.Max(0f, manaPotionRegenBonusPerUse);
            manaPotionRegenBonus = Mathf.Clamp(manaPotionRegenBonus, 0f, Mathf.Max(0f, maxManaPotionRegenBonus));
        }

        public void SetMana(float value)
        {
            currentMana = Mathf.Clamp(value, 0f, maxMana);
        }
    }
}
