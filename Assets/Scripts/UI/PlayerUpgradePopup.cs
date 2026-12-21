using System.Collections;
using TMPro;
using UnityEngine;

public class PlayerUpgradePopup : MonoBehaviour
{
    [SerializeField] private TextMeshPro popupText;
    [SerializeField] private float duration = 0.5f;

    private Coroutine _hideRoutine;

    private void Awake()
    {
        if (popupText != null) popupText.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        PlayerProgress.AbilityUnlocked += Show;
    }

    private void OnDisable()
    {
        PlayerProgress.AbilityUnlocked -= Show;
        if (popupText != null) popupText.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (popupText != null && popupText.gameObject.activeSelf)
        {
            Vector3 scale = popupText.transform.localScale;
            scale.x = Mathf.Abs(scale.x) * Mathf.Sign(transform.lossyScale.x);
            popupText.transform.localScale = scale;
        }
    }


    private void Show(AbilityType ability)
    {
        if (popupText == null) return;

        if (_hideRoutine != null) StopCoroutine(_hideRoutine);
        popupText.text = $"Unlocked: {FormatAbilityName(ability)}";
        popupText.gameObject.SetActive(true);
        _hideRoutine = StartCoroutine(HideAfterDelay());
    }
    
    private string FormatAbilityName(AbilityType ability)
    {
        return ability switch
        {
            AbilityType.DoubleJump => "Double Jump",
            AbilityType.Dash => "Dash",
            AbilityType.WallCling => "Wall Cling",
            AbilityType.WallJump => "Wall Jump",
            AbilityType.Glide => "Glide",
            _ => ability.ToString()
        };
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSecondsRealtime(duration);
        if (popupText != null) popupText.gameObject.SetActive(false);
        _hideRoutine = null;
    }
}
