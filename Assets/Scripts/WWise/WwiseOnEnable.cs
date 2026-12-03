using UnityEngine;

/// <summary>
/// Posts one Wwise event each time this object is enabled. Put it under an interest point: interest points
/// start inactive and SceneEventManager enables them when the player walks into their zone.
/// </summary>
public class WwiseOnEnable : MonoBehaviour
{
    [SerializeField] private string eventName = "";

    private bool bankLoaded;

    private void OnEnable()
    {
        if (string.IsNullOrEmpty(eventName)) return;

        // Events posted by name don't load their auto-defined SoundBank; load it once, the bank manager ref-counts.
        if (!bankLoaded)
        {
            AkBankManager.LoadBank(eventName, false, false, AkBankTypeEnum.AkBankType_Event);
            bankLoaded = true;
        }

        if (AkUnitySoundEngine.PostEvent(eventName, gameObject) == AkUnitySoundEngine.AK_INVALID_PLAYING_ID)
            Debug.LogWarning($"{name}: Wwise event '{eventName}' did not start. Is it in the SoundBanks?", this);
    }
}
