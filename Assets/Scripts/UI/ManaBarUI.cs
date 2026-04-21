using Assets.Scripts.Player;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.UI
{
    public class ManaBarUI: MonoBehaviour
    {
        [SerializeField] private PlayerMana targetMana;
        [SerializeField] private Slider slider;

        private void Awake()
        {
            if (targetMana == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                    targetMana = player.GetComponent<PlayerMana>();
            }
        }

        private void Start()
        {
            if (targetMana != null && slider != null)
            {
                slider.maxValue = targetMana.MaxMana;
                slider.value = targetMana.CurrentMana;
            }
        }

        private void Update()
        {
            if (targetMana == null || slider == null)
                return;

            slider.maxValue = targetMana.MaxMana;
            slider.value = targetMana.CurrentMana;
        }
    }
}
