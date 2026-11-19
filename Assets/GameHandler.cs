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
    // Every part of this grammar has a bounded length, so the model always reaches the end quickly.
    // (The old [a-zA-z' -]+ and [0-9]+ rules had no upper limit, so the model could sometimes keep
    // generating name characters or digits for a very long time.)
    const string CharacterPromptGrammar =
        "root ::= \"Name: \" name \" \" name \", Health: \" health\n" +
        "name ::= [A-Z] [a-z']{1,14}\n" +
        "health ::= \"7\" [5-9] | [89] [0-9] | \"1\" [0-9] [0-9] | \"200\"";

    // Hard cap on generated tokens. "Name: Xxxxx Yyyyy, Health: 123" is roughly 15 tokens.
    const int MaxCharacterTokens = 40;

    LLMAgent Agent = null;

    private void Awake()
    {

        Agent = GetComponent<LLMUnity.LLMAgent>();
        Agent.seed = Random.Range(1, 10000);

    }

    private void Start()
    {

        Character Hero = new Character(0);
        Character EnemyOne = new Character(0);

        StartCoroutine(GenerateAllCharacters(Hero, EnemyOne));

    }

    // Run requests one after another. Both share the same LLMAgent (one chat history and one
    // grammar/settings), so firing them at the same time made them compete and mix their history.
    IEnumerator GenerateAllCharacters(Character Hero, Character EnemyOne)
    {
        yield return GenerateCharacterDetails(true, Hero);
        yield return GenerateCharacterDetails(false, EnemyOne);
    }

    IEnumerator GenerateCharacterDetails(bool IsPlayer, Character C)
    {

        Agent.grammar = CharacterPromptGrammar;
        Agent.numPredict = MaxCharacterTokens;

        string SelectedPrompt = IsPlayer ? HeroGenPrompt : EnemyGenPrompt;

        // addToHistory = false: each character is a fresh, independent request, so the prompt
        // doesn't grow with earlier answers and no ClearHistory() is needed afterwards.
        Task<string> task = Agent.Chat(SelectedPrompt, null, null, false);

        while (!task.IsCompleted) {
            yield return null;
        }

        Debug.Log(task.Result);

        string Name;
        string Health;

        ParseCharacterDetails(task.Result, out Name, out Health);

        C.Name = Name;
        C.Health = int.Parse(Health);

    }

    IEnumerator GenerateAbilities()
    {
        yield return null;
    }

    void ParseCharacterDetails(string LLMOutput, out string Name, out string Health)
    {

        // Output looks like "Name: First Last, Health: 123" (guaranteed by the grammar).
        var Match = System.Text.RegularExpressions.Regex.Match(LLMOutput, @"Name:\s*(.+?),\s*Health:\s*(\d+)");

        Name = Match.Groups[1].Value.Trim();
        Health = Match.Groups[2].Value;

        Debug.Log(Name);
        Debug.Log(Health);


    }

}

