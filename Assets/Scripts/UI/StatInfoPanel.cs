using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StatInfoPanel : MonoBehaviour
{
    // Singleton instance so our ECS System can easily find it
    public static StatInfoPanel Instance { get; private set; }

    [Header("Panel Container")]
    public GameObject PanelContainer; // The main UI background panel to toggle on/off

    [Header("Basic Info")]
    public Image AvatarImage;
    public TMP_Text NameText;
    public TMP_Text TypeText;

    [Header("Stats")]
    public TMP_Text HealthText;
    public TMP_Text AttackText;
    public TMP_Text SpeedText;
    public TMP_Text RangeText;
    public TMP_Text DefenseText;

    private void Awake()
    {
        if (Instance == null) 
        {
            Instance = this;
        }
        else 
        {
            Destroy(gameObject);
        }
        
        HidePanel(); // Make sure it starts hidden!
    }

    public void ShowPanel() => PanelContainer.SetActive(true);
    public void HidePanel() => PanelContainer.SetActive(false);
}
