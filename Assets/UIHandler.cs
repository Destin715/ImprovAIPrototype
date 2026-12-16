using TMPro;
using UnityEngine;

public class UIHandler : MonoBehaviour
{

    public static UIHandler Instance;

    [SerializeField] TextMeshProUGUI StorybookTMP = null;

    private void Awake()
    {

        if (Instance == null) {
            Instance = this;
        }

    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        ShowDisableStorybookText(false);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void DisplayStorybookText(string Text)
    {

        ShowDisableStorybookText(true);
        StorybookTMP.text = Text;

    }

    public void ShowDisableStorybookText(bool Value)
    {
        StorybookTMP.enabled = Value;
    }


}
