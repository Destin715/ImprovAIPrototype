using TMPro;
using UnityEngine;

public class TextUIHandler : MonoBehaviour
{

    public static TextUIHandler Instance;

    [SerializeField] TextMeshProUGUI StorybookTMP = null;

    string CurrentFullText = "";
    string CurrentDisplayText = "";

    float BetweenCharsTime = 0.1f;
    float BetweenCharsTimer = 0.0f;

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

        if (CurrentFullText != "" && CurrentFullText == CurrentDisplayText) {

            if (Input.GetKeyDown(KeyCode.Return)) {

                GameHandler.Instance.TextIsDone();

            }

        }

        if (CurrentFullText != "" && CurrentFullText != CurrentDisplayText) {

            if (Input.GetKeyDown(KeyCode.Return)) {
                CurrentDisplayText = CurrentFullText;
            }  else {

                BetweenCharsTimer -= Time.deltaTime;

                if (BetweenCharsTimer <= 0.0f) {
                    CurrentDisplayText += CurrentFullText[CurrentDisplayText.Length];
                    BetweenCharsTimer = BetweenCharsTime;
                }

            }

            StorybookTMP.text = CurrentDisplayText;

        }

    }

    public void DisplayStorybookText(string Text)
    {

        GameHandler.Instance.WaitingForPlayerToMoveOffText = true;

        ShowDisableStorybookText(true);
        CurrentFullText = Text;
        CurrentDisplayText = "";
        //StorybookTMP.text = Text;
        CameraHandler.Instance.GoToTextPosition();
    }

    public void ShowDisableStorybookText(bool Value)
    {
        StorybookTMP.enabled = Value;
        CameraHandler.Instance.GoToMainPosition();
        CurrentFullText = "";
    }


}
