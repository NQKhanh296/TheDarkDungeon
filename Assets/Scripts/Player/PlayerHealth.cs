using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets.Scripts
{
    public class PlayerHealth : Health
    {
        protected UIManager UIManager;
        protected override void Awake()
        {
            base.Awake();
            UIManager = FindFirstObjectByType<UIManager>();
        }
        protected override void OnDeath()
        {
            isDead = true;
            Debug.Log("PLAYER DIED");

            PlayerController controller = GetComponent<PlayerController>();
            if (controller != null)
                controller.DisableMovement();
            UIManager.ShowLoseMenu();
        }
    }
}
