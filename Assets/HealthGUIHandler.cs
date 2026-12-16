using UnityEditor;

using MoreMountains.Tools;
using TMPro;
using UnityEngine;

public class HealthGUIHandler : MonoBehaviour
{


    [SerializeField] TextMeshProUGUI NameTxt;
    [SerializeField] TextMeshProUGUI ArmorTxt;
    [SerializeField] MMProgressBar HealthBar;

    Character LinkedCharacter = null;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
        if (LinkedCharacter != null) {

            ArmorTxt.text = LinkedCharacter.CurrentArmor.ToString();

            if (LinkedCharacter.Health / LinkedCharacter.MaxHealth != HealthBar.BarTarget) {
                HealthBar.UpdateBar01((float)LinkedCharacter.Health / (float)LinkedCharacter.MaxHealth);
            }


        }

    }

    public void SetLinkedCharacter(Character C)
    {

        LinkedCharacter = C;

        NameTxt.text = C.Name;

    }

}
