using TMPro;
using UnityEngine;
using System.Collections.Generic;
using UnityEditor.ShaderKeywordFilter;

public class TextUIHandler : MonoBehaviour
{

    public static TextUIHandler Instance;

    [SerializeField] TextMeshProUGUI StorybookTMP = null;

    string CurrentFullText = "";
    string CurrentDisplayText = "";

    float BetweenCharsTime = 0.1f;
    float BetweenCharsTimer = 0.0f;

    bool InputText = false;

    int TotalInputChoices = 0;
    int InputChoice = 0;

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

            if (InputText) {

                if (Input.GetKeyDown(KeyCode.Alpha1)) {
                    InputChoice = 1;
                    InputText = false;
                    GameHandler.Instance.TextIsDone(InputChoice);
                }
                else if (Input.GetKeyDown(KeyCode.Alpha2) && TotalInputChoices >= 2)
                {
                    InputChoice = 2;
                    InputText = false;
                    GameHandler.Instance.TextIsDone(InputChoice);
                } else if (Input.GetKeyDown(KeyCode.Alpha3) && TotalInputChoices >= 3) {
                    InputChoice = 3;
                    InputText = false;
                    GameHandler.Instance.TextIsDone(InputChoice);
                }

            } else if (Input.GetKeyDown(KeyCode.Return)) {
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

        InputText = false;

    }

    public void ShowDisableStorybookText(bool Value)
    {
        StorybookTMP.enabled = Value;
        CameraHandler.Instance.GoToMainPosition();
        CurrentFullText = "";
    }

    public void DisplayPlayerAbilityChoiceText(List<Ability> AbilitiesToShow)
    {

        string AbilityText = "Choose an ability:\n\n";

        int Counter = 0;

        foreach (Ability A in AbilitiesToShow) {
            AbilityText += $"{Counter + 1}) {A.Name}\n";
            AbilityText += A.IsOffensive() ? $"Damage Dealt: {A.Attack}\n" : $"Armor Given: {A.Armor}\n";
            AbilityText += A.ThisSEType == StatusEffectType.None ? "\n\n" : $"Status Effect: {A.ThisSEType.ToString()}\n\n";
            Counter++;
        }

        GameHandler.Instance.WaitingForPlayerToMoveOffText = true;

        ShowDisableStorybookText(true);
        CurrentFullText = AbilityText;
        CurrentDisplayText = "";
        //StorybookTMP.text = Text;
        CameraHandler.Instance.GoToTextPosition();

        InputText = true;

        TotalInputChoices = Counter;
        InputChoice = 0;

    }

    public void DisplayEnemyTargetChoiceText(List<Character> Enemies)
    {

        string EnemyText = "Choose an enemy to target:\n\n";

        int Counter = 0;

        foreach (Character C in Enemies) {

            if (C.IsDead()) {
                continue;
            }

            EnemyText += $"{Counter + 1}) {C.Name}\n";
            Counter++;
        }

        GameHandler.Instance.WaitingForPlayerToMoveOffText = true;

        ShowDisableStorybookText(true);
        CurrentFullText = EnemyText;
        CurrentDisplayText = "";
        //StorybookTMP.text = Text;
        CameraHandler.Instance.GoToTextPosition();

        InputText = true;

        TotalInputChoices = Counter;
        InputChoice = 0;

    }

    public void InstaSetText(string Text)
    {
        StorybookTMP.text = Text;
        CurrentDisplayText = Text;
        CurrentFullText = Text;
    }


}
