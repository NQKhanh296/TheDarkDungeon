using Assets.Scripts.Buffs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.UI
{
    public class BuffChoiceUI : MonoBehaviour
    {
        public static BuffChoiceUI Instance { get; private set; }

        [Header("Root")]
        [SerializeField] private GameObject panelRoot;

        [Header("Choice Buttons")]
        [SerializeField] private Button[] choiceButtons;

        [Header("Choice Labels")]
        [SerializeField] private TMP_Text[] nameTexts;
        [SerializeField] private TMP_Text[] descriptionTexts;

        private Action<BuffDefinition> onBuffSelected;
        private List<BuffDefinition> currentChoices = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (panelRoot != null)
                panelRoot.SetActive(false);
        }

        public void ShowChoices(List<BuffDefinition> choices, Action<BuffDefinition> onSelected)
        {
            if (choices == null || choices.Count == 0)
                return;

            currentChoices = choices;
            onBuffSelected = onSelected;

            if (panelRoot != null)
                panelRoot.SetActive(true);

            Time.timeScale = 0f;

            for (int i = 0; i < choiceButtons.Length; i++)
            {
                bool hasChoice = i < currentChoices.Count;

                choiceButtons[i].gameObject.SetActive(hasChoice);

                if (!hasChoice)
                    continue;

                BuffDefinition buff = currentChoices[i];

                if (i < nameTexts.Length && nameTexts[i] != null)
                    nameTexts[i].text = buff.displayName;

                if (i < descriptionTexts.Length && descriptionTexts[i] != null)
                    descriptionTexts[i].text = buff.description;

                choiceButtons[i].onClick.RemoveAllListeners();

                int capturedIndex = i;
                choiceButtons[i].onClick.AddListener(() => SelectChoice(capturedIndex));
            }
        }

        public void Hide()
        {
            if (panelRoot != null)
                panelRoot.SetActive(false);

            Time.timeScale = 1f;
        }

        private void SelectChoice(int index)
        {
            if (index < 0 || index >= currentChoices.Count)
                return;

            BuffDefinition selectedBuff = currentChoices[index];

            Hide();
            onBuffSelected?.Invoke(selectedBuff);
        }
    }
}
