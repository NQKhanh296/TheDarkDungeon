using Assets.Scripts;
using Assets.Scripts.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI promptText;
    [SerializeField] private Vector3 screenOffset = new(0, 60f, 0);
    [SerializeField] private Transform followTarget;
    [SerializeField] private float promptFontScale = 0.85f;

    private IInteractable current;
    private Collider2D currentCollider;
    private bool acceptInput = true;
    private float defaultFontSize;
    private PlayerHealth playerHealth;
    private PlayerMana playerMana;

    private void Awake()
    {
        playerHealth = GetComponentInParent<PlayerHealth>();
        if (playerHealth == null)
            playerHealth = GetComponentInChildren<PlayerHealth>();

        playerMana = GetComponentInParent<PlayerMana>();
        if (playerMana == null)
            playerMana = GetComponentInChildren<PlayerMana>();

        if (promptText != null)
        {
            defaultFontSize = promptText.fontSize;
            promptText.fontSize = defaultFontSize * promptFontScale;
            promptText.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (current == null) return;
        if (!acceptInput) return;
        if (Keyboard.current.eKey.wasPressedThisFrame) 
        {
            Debug.Log($"E");
            current.Interact();
        }
    }
    private void LateUpdate()
    {
        if (promptText == null || !promptText.gameObject.activeSelf)
            return;

        if (current != null)
            promptText.text = current.PromptText;

        Vector3 screenPos = Camera.main.WorldToScreenPoint(followTarget.position);
        promptText.transform.position = screenPos + screenOffset;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (current != null) return;

        var interactable = other.GetComponentInParent<IInteractable>();
        if (interactable == null) return;

        current = interactable;
        currentCollider = other;
        if (interactable is WeaponPickup wp)
        {
            var holder = GetComponentInParent<WeaponHolder>();
            if (holder == null) holder = GetComponentInChildren<WeaponHolder>();

            Debug.Log($"Binding holder: {(holder == null ? "NULL" : holder.name)}");
            wp.SetHolder(holder);
        }
        else if (interactable is ConsumablePickup consumablePickup)
        {
            consumablePickup.SetCollector(playerHealth, playerMana);
        }

        if (promptText != null)
        {
            promptText.text = current.PromptText;
            promptText.gameObject.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other != currentCollider) return;

        if (current is WeaponPickup wp)
            wp.SetHolder(null);
        else if (current is ConsumablePickup consumablePickup)
            consumablePickup.SetCollector(null, null);

        current = null;
        currentCollider = null;

        if (promptText != null)
            promptText.gameObject.SetActive(false);
    }
    public void HideInteractionText()
    {
        if (promptText != null)
            promptText.gameObject.SetActive(false);
    }
    public void ShowInteractionText()
    {
        if (promptText != null && current != null)
        {
            promptText.text = current.PromptText;
            promptText.gameObject.SetActive(true);
        }
    }
    public void DisableInput()
    {
        acceptInput = false;
    }
    public void EnableInput()
    {
        acceptInput = true;
    }
}
