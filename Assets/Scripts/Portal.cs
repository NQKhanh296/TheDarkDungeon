using Assets.Scripts;
using Assets.Scripts.Buffs;
using Assets.Scripts.UI;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Portal : MonoBehaviour, IInteractable
{
    public string PromptText => "Press E";
    public int Priority => 10;

    public void Interact()
    {
        if (RunManager.Instance == null)
            return;

        // LAST LEVEL → WIN
        if (RunManager.Instance.IsLastLevel)
        {
            FindFirstObjectByType<UIManager>()?.ShowWinMenu();
            return;
        }

        // NOT LAST → SHOW BUFF CHOICES
        if (BuffDatabase.Instance == null || BuffChoiceUI.Instance == null)
        {
            RunManager.Instance.AdvanceLevel();
            GoToNextLevel();
            return;
        }

        List<BuffDefinition> choices = BuffDatabase.Instance.GetRandomBuffChoices(3);

        if (choices == null || choices.Count == 0)
        {
            RunManager.Instance.AdvanceLevel();
            GoToNextLevel();
            return;
        }

        BuffChoiceUI.Instance.ShowChoices(choices, OnBuffSelected);
    }

    private void OnBuffSelected(BuffDefinition buff)
    {
        if (RunManager.Instance == null)
            return;

        RunManager.Instance.AddBuff(buff);
        RunManager.Instance.AdvanceLevel();

        GoToNextLevel();
    }

    private void GoToNextLevel()
    {
        if (RunManager.Instance == null)
        {
            SceneManager.LoadScene("Level1");
            return;
        }

        string nextSceneName = RunManager.Instance.CurrentLevel switch
        {
            2 => "Level2",
            3 => "Level3",
            _ => "Level1",
        };

        SceneManager.LoadScene(nextSceneName);
    }
}
