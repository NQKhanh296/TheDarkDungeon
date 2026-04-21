using Assets.Scripts.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Assets.Scripts.Buffs
{
    public class BuffChoiceUITest : MonoBehaviour
    {

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.bKey.wasPressedThisFrame)
                return;

            if (BuffDatabase.Instance == null || BuffChoiceUI.Instance == null)
                return;

            List<BuffDefinition> choices = BuffDatabase.Instance.GetRandomBuffChoices(3);

            BuffChoiceUI.Instance.ShowChoices(choices, OnBuffPicked);
        }

        private void OnBuffPicked(BuffDefinition buff)
        {
            Debug.Log("Picked buff: " + buff.displayName);

            if (RunManager.Instance != null)
                RunManager.Instance.AddBuff(buff);
        }
    }   
}
