using UnityEngine;
using LLMUnity;
using System.Collections.Generic;
using System.Collections;
using System.Threading.Tasks;
using JetBrains.Annotations;

public struct Ability
{

    public string Name;
    public int Attack;
    public int Armor;

    public Ability(string name, int attack, int armor)
    {
        this.Name = name;
        this.Attack = attack;
        this.Armor = armor;
    } 

}

public struct Character
{

    public string Name;
    public int Health;
    public int CurrentArmor;
    public List<Ability> OwnedAbilities;

    public Character(string name, int StartingHealth, List<Ability> StartingAbilities)
    {
        Name = name;
        Health = StartingHealth;
        OwnedAbilities = StartingAbilities;
        CurrentArmor = 0;
    }

    public Character(int StartingHealth)
    {
        Health = StartingHealth;
        OwnedAbilities = new List<Ability>();
        CurrentArmor = 0;
        Name = "";
    }

}


public class GameHandler : MonoBehaviour
{

    const string HeroGenPrompt = "Please Generate the Name and Health stat for a hero in a fantasy RPG. The health stat should be between 75-200. The name should be a first name and last name and nothing else - no prefixes or suffixes or additional names. Do not add a description of the character. Please do not include any offensive material.";
    const string EnemyGenPrompt = "Please Generate the Name and Health stat for an enemy in a fantasy RPG. The health stat should be between 75-200. The name should be a first name and last name and nothing else - no prefixes or suffixes or additional names. Do not add a description of the character. Please do not include any offensive material.";

    const string AbilityGenPrompt = "Please Generate the Name and Attack stat for a character in a fantasy RPG. The Attack stat should be between 1-99. The name should be creative. Do not add a description of the character. Please do not include any offensive material.";

    //Grammar generated with help from Claude AI.
    const string CharacterPromptGrammar = "root ::= \"Name: \" name \" \" name \" Health: \" health \n" +
                                          "name ::= [A-Z][a-z]{2,11}\n" + " health ::= [0-9]{2,3}";

    //Grammar generated with help from Claude AI.
    const string AbilityPromptGrammar = "root ::= \"Name: \" name \" Attack: \" attack \" ArmorGiven: \" armor \n" +
                                          "name ::= [A-Z][a-z]{2,11}\n" + " attack ::= [0-9]{1,2}\n" + " armor ::= [0-9]{1,2}";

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

    }

    IEnumerator GenerateCharacterDetails(bool IsPlayer, Character C)
    {

        RandomizeLLMSeed();

        Agent.grammar = CharacterPromptGrammar;

        string SelectedPrompt = IsPlayer ? HeroGenPrompt : EnemyGenPrompt;

        Task<string> _Task = Agent.Chat(SelectedPrompt, null, null, true);

        while (!_Task.IsCompleted) {
            yield return null;
        }

        Debug.Log(_Task.Result);

        string Name;
        string Health;

        ParseCharacterDetails(_Task.Result, out Name, out Health);

        C.Name = Name;
        C.Health = int.Parse(Health);

        for (int i = 0; i < AbilitiesPerChar; i++) {

            SelectedPrompt = AbilityGenPrompt;

            Agent.grammar = AbilityPromptGrammar;
            RandomizeLLMSeed();

            Task<string> AbilityTask = Agent.Chat(SelectedPrompt, null, null, true);

            while (!AbilityTask.IsCompleted) {
                yield return null;
            }

            string AbilityName;
            string Attack;
            string ArmorGiven;

            Debug.Log(AbilityTask.Result);

            ParseAbilityDetails(AbilityTask.Result, out AbilityName, out Attack, out ArmorGiven);

            C.OwnedAbilities.Add(new Ability(AbilityName, int.Parse(Attack), int.Parse(ArmorGiven)));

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

        Debug.Log(Name);
        Debug.Log(Health);


    }

    void ParseAbilityDetails(string LLMOutput, out string Name, out string Attack, out string ArmorGiven)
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

        ArmorGiven = Workspace;

        Debug.Log(Name);
        Debug.Log(Attack);
        Debug.Log(ArmorGiven);


    }

    void RandomizeLLMSeed()
    {
        Agent.seed = Random.RandomRange(1, 1000000);
    }

}

