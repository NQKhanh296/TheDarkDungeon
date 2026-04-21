using Assets.Scripts;
using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    [SerializeField] private Health targetHealth;
    [SerializeField] private Slider slider;

    private void Awake()
    {
        if (targetHealth == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                targetHealth = player.GetComponent<Health>();
        }
    }

    private void Start()
    {
        if (targetHealth != null && slider != null)
        {
            slider.maxValue = targetHealth.MaxHP;
            slider.value = targetHealth.CurrentHP;
        }
    }

    private void Update()
    {
        if (targetHealth == null || slider == null) return;

        slider.value = targetHealth.CurrentHP;
    }
}
