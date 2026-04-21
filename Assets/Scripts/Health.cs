using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets.Scripts
{
    public class Health : MonoBehaviour, IDamageable
    {
        public int maxHP = 100;

        protected int currentHP;
        protected bool isDead = false;
        protected bool isInvulnerable = false;

        public int CurrentHP => currentHP;
        public int MaxHP => maxHP;
        public bool IsDead => isDead;
        public bool IsInvulnerable => isInvulnerable;

        protected virtual void Awake()
        {
            currentHP = maxHP;
        }

        public void TakeDamage(int damage)
        {
            if (isDead) return;
            if (isInvulnerable) return;

            currentHP -= damage;
            currentHP = Mathf.Clamp(currentHP, 0, maxHP);

            Debug.Log($"{gameObject.name} took {damage} damage. HP: {currentHP}/{maxHP}");

            if (currentHP <= 0)
                OnDeath();
        }

        public void Heal(int amount)
        {
            if (isDead || amount <= 0)
                return;

            currentHP += amount;
            currentHP = Mathf.Clamp(currentHP, 0, maxHP);
        }

        protected virtual void OnDeath()
        {
            isDead = true;
            Debug.Log($"{gameObject.name} died");

            Destroy(gameObject);
        }

        public void SetInvulnerable(bool value)
        {
            isInvulnerable = value;
        }
    }
}
