using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoadingScreenHandler : MonoBehaviour
{

    public static LoadingScreenHandler Instance;

    [SerializeField] TextMeshProUGUI LoadingTMP = null;
    [SerializeField] Image Background = null;

    int TextPhase = 0;

    bool IsLoading = true;

    private void Awake()
    {
        Instance = this;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

        StartCoroutine(LoadingAnimation());
        
    }

    // Update is called once per frame
    void Update()
    {
        
        if (!IsLoading) {

            Color NewColor = Background.color;
            NewColor.a = Mathf.Lerp(Background.color.a, 0, Time.deltaTime * 1);

            Background.color = NewColor;

        }

    }

    IEnumerator LoadingAnimation()
    {

        do {

            string NewText = "Loading";

            for (int i = 1; i < TextPhase; i++) {

                NewText += ".";

            }

            LoadingTMP.text = NewText;

            yield return new WaitForSeconds(1);

            TextPhase++;

            if (TextPhase > 4) {
                TextPhase = 0;
            }

        } while (IsLoading);

    }

    public void StartFadeOut()
    {
        IsLoading = false;
        LoadingTMP.enabled = false;
    }

}
