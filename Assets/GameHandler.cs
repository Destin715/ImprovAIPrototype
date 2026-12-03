using UnityEngine;
using LLMUnity;
using System.Collections.Generic;
using System.Collections;
using System.Threading.Tasks;
using JetBrains.Annotations;

public enum StatusEffectType
{
    None,
    Burn,
    ArmorDegrade,
    Stunned
}

public struct StatusEffect
{
    public StatusEffectType ThisSEType;
    public int Stacks;
    public int StacksDecrementedPerTurn;
    public string Name;

    public StatusEffect(StatusEffectType SEType)
    {
        Stacks = 0;
        StacksDecrementedPerTurn = 3;
        ThisSEType = SEType;
        Name = "";
        
        SetName();

    }

    public StatusEffect(StatusEffectType SEType, int StacksDecPerTurn)
    {
        Stacks = 0;
        StacksDecrementedPerTurn = StacksDecPerTurn;
        ThisSEType = SEType;
        Name = "";

        SetName();

    }

    public void AddStacks(int StacksToAdd)
    {
        Stacks += StacksToAdd;
    }

    public void RemoveStacks(int StacksToRemove)
    {
        Stacks -= StacksToRemove;
    }

    void SetName()
    {

        string NameString = "None";

        switch (ThisSEType) {

            case StatusEffectType.Burn:
                NameString = "Burn";
                break;

            case StatusEffectType.ArmorDegrade:
                NameString = "Armor Degrade";
                break;

            case StatusEffectType.Stunned:
                NameString = "Stunned";
                break;
        }

        Name = NameString;

    }

}

public struct Ability
{

    public string Name;
    public int Attack;
    public int Armor;
    public StatusEffectType ThisSEType;


    public Ability(string name, int attack, int armor, StatusEffectType SEType)
    {
        this.Name = name;
        this.Attack = attack;
        this.Armor = armor;

        ThisSEType = SEType;

    }

}


public class GameHandler : MonoBehaviour
{

    const string HeroGenPrompt = "Please Generate the Name and Health stat for a hero in a fantasy RPG. The health stat should be between 75-200. The name should be a first name and last name and nothing else - no prefixes or suffixes or additional names. Do not add a description of the character. Please do not include any offensive material.";
    const string EnemyGenPrompt = "Please Generate the Name and Health stat for an enemy in a fantasy RPG. The health stat should be between 75-200. The name should be a first name and last name and nothing else - no prefixes or suffixes or additional names. Do not add a description of the character. Please do not include any offensive material.";

    const string AbilityGenPrompt = "Please Generate the Name, Attack, ArmorGiven, and StatusEffect stats for an ability on a character in a fantasy RPG. The Attack stat should be between 1-99. The name should be creative. Do not add a description of the character. About 66% percent of the time, a status effect should be applied to an ability. Armor Given describes the defensive armor given to the player when enacted. Generally should be inversely correlated to high attack., very possible this is 0. If there is no Status Effect, se_type should return 0. Else, it should returen 1, 2, or 3. Please do not include any offensive material.";

    //Grammar generated with help from Claude AI.
    const string CharacterPromptGrammar = "root ::= \"Name: \" name \" \" name \" Health: \" health \n" +
                                          "name ::= [A-Z][a-z]{2,11}\n" + " health ::= [0-9]{2,3}";

    //Grammar generated with help from Claude AI.
    const string AbilityPromptGrammar = "root ::= \"Name: \" name \" Attack: \" attack \" ArmorGiven: \" armor \" StatusEffect_Type: \" setype \n" +
                                          "name ::= [A-Z][a-z]{2,11}\n" + " attack ::= [0-9]{1,2}\n" + " armor ::= [0-9]{1,2}\n" + " setype ::= [0-3]{1}";

    LLMAgent Agent = null;

    const int AbilitiesPerChar = 3;

    private void Awake()
    {

        Agent = GetComponent<LLMUnity.LLMAgent>();
        RandomizeLLMSeed();

    }

    private void Start()
    {

        Character Hero = new Character(0);
        Character EnemyOne = new Character(0);

        StartCoroutine(GenerateAllCharacters());

    }

    IEnumerator GenerateAllCharacters()
    {

        Character Hero = new Character(0);
        Character EnemyOne = new Character(0);
        Character EnemyTwo = new Character(0);
        Character EnemyThree = new Character(0);

        yield return GenerateCharacterDetails(true, Hero);
        yield return GenerateCharacterDetails(false, EnemyOne);
        yield return GenerateCharacterDetails(false, EnemyTwo);
        yield return GenerateCharacterDetails(false, EnemyThree);

        Hero.PrintCharacterDetails();
        EnemyOne.PrintCharacterDetails();
        EnemyTwo.PrintCharacterDetails();
        EnemyThree.PrintCharacterDetails();

    }

    IEnumerator GenerateCharacterDetails(bool IsPlayer, Character C)
    {

        RandomizeLLMSeed();

        Agent.grammar = CharacterPromptGrammar;

        string SelectedPrompt = IsPlayer ? HeroGenPrompt : EnemyGenPrompt;

        Task<string> _Task = Agent.Chat(SelectedPrompt, null, null, false);

        while (!_Task.IsCompleted) {
            yield return null;
        }

        //Debug.Log(_Task.Result);

        string Name;
        string Health;

        ParseCharacterDetails(_Task.Result, out Name, out Health);

        C.Name = Name;
        C.Health = int.Parse(Health);

        for (int i = 0; i < AbilitiesPerChar; i++) {

            SelectedPrompt = AbilityGenPrompt;

            Agent.grammar = AbilityPromptGrammar;
            RandomizeLLMSeed();

            Task<string> AbilityTask = Agent.Chat(SelectedPrompt, null, null, false);

            while (!AbilityTask.IsCompleted) {
                yield return null;
            }

            Debug.Log(AbilityTask.Result);

            string AbilityName;
            string Attack;
            string ArmorGiven;
            string String_StatusEffectType;

            ParseAbilityDetails(AbilityTask.Result, out AbilityName, out Attack, out ArmorGiven, out String_StatusEffectType);

            C.OwnedAbilities.Add(new Ability(AbilityName, int.Parse(Attack), int.Parse(ArmorGiven), StatusEffectType.None));

        }

        Agent.ClearHistory();

    }

    IEnumerator GenerateAbilities()
    {
        yield return null;
    }

    void ParseCharacterDetails(string LLMOutput, out string Name, out string Health)
    {

        string Workspace = LLMOutput;

        int Index = Workspace.IndexOf(" ");
        Workspace = Workspace.Substring(Index).Trim();

        Index = Workspace.IndexOf(" ");
        Name = Workspace.Substring(0, Index);

        Workspace = Workspace.Substring(Index).Trim();
        Index = Workspace.IndexOf(" ");

        Name += " " + Workspace.Substring(0, Index);

        //Health
        Index = Workspace.IndexOf(':');
        Workspace = Workspace.Substring(Index + 2);

        Health = Workspace;


    }

    void ParseAbilityDetails(string LLMOutput, out string Name, out string Attack, out string ArmorGiven, out string String_StatusEffectType)
    {

        string Workspace = LLMOutput;

        int Index = Workspace.IndexOf(" ");
        Workspace = Workspace.Substring(Index).Trim();

        Index = Workspace.IndexOf(" ");
        Name = Workspace.Substring(0, Index);

        //Attack
        Index = Workspace.IndexOf(':');
        Workspace = Workspace.Substring(Index + 2);

        Index = Workspace.IndexOf(' ');
        Attack = Workspace.Substring(0, Index).Trim();

        //ArmorGiven
        Index = Workspace.IndexOf(':');
        Workspace = Workspace.Substring(Index + 2);

        Index = Workspace.IndexOf(' ');
        ArmorGiven = Workspace.Substring(0, Index).Trim();

        //StatusEffectType
        Index = Workspace.IndexOf(':');
        Workspace = Workspace.Substring(Index + 2);

        String_StatusEffectType = Workspace;

    }

    void RandomizeLLMSeed()
    {
        Agent.seed = Random.Range(1, 1000000);
    }

}

