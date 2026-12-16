using UnityEngine;
using LLMUnity;
using System.Collections.Generic;
using System.Collections;
using System.Threading.Tasks;
using JetBrains.Annotations;
using static UnityEngine.Rendering.DebugUI.Table;
using System.Diagnostics.Contracts;
using UnityEngine.TextCore.Text;
using System;
using System.Reflection.Metadata;

public enum GameState
{
    Loading,
    PlayerTurn,
    EnemyTurn
}

public enum StatusEffectType
{
    None,
    Burn,
    Blinded,
    Frozen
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

            case StatusEffectType.Blinded:
                NameString = "Blinded";
                break;

            case StatusEffectType.Frozen:
                NameString = "Frozen";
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

        //We have to enforce strict offensive/defensive abilities because the LLM is not cooperating.
        if (Attack > Armor) {
            Armor = 0;
        } else {
            Attack = 0;
        }

        ThisSEType = SEType;

    }

    public string GetPrintString()
    {

        return $"{Name}: Attack: {Attack}, Armor: {Armor}";

    }

    public bool IsOffensive()
    {
        return Attack > Armor;
    }

}


public class GameHandler : MonoBehaviour
{

    public static GameHandler Instance;

    const string LocationGenPrompt = "Please generate the name of a location for a battle in a fantasy setting. Write only the name.";

    const string BeginningStoryReadOnlyPrompt = "You are a fantasy writer describing the start of a battle between fantasy characters. Characters are meeting for the first time before they start fighting. The location of the battle is named [Location]. The hero's name is [Hero]. The enemy names are [1], [2], and [3]. Write some narration setting the scene.";

    const string HeroGenPrompt = "Please Generate the Name and Health stat for a hero in a fantasy RPG. The health stat should be between 75-200. The name should be a first name and last name and nothing else - no prefixes or suffixes or additional names. Do not add a description of the character. Please do not include any offensive material.";
    const string EnemyGenPrompt = "Please Generate the Name and Health stat for an enemy in a fantasy RPG. The health stat should be between 75-200. The name should be a first name and last name and nothing else - no prefixes or suffixes or additional names. Do not add a description of the character. Please do not include any offensive material.";

    
    const string AbilityGenPrompt = "Please Generate the Name, Attack, ArmorGiven, and StatusEffect stats for an ability on a character in a fantasy RPG. The Attack stat should be between 1-99. The name should be creative. Do not add a description of the character. About 66% percent of the time, a status effect should be applied to an ability. If Armor Given is higher than attack, this ability will be used as a defensive ability and it should be named as such. For se_type, 0 means no status effect, 1 means Burn, 2 means Blinded, 3 means Frozen. The ability names should relate to the status effect they give. Please do not include any offensive material.";
    
    //We redefine this below so we can plug actual variables into it but this is the unaltered version.
    const string AbilityApplyPromptReadOnly = "You are a fantasy writer describing a battle between fantasy characters. Certain abilities are offensive, some are defensive. Some of them have an elemental power. [Caster] cast the spell [Spell] is a[Defensive / Offensive] spell that was used on [Target], who is a[Hero / Enemy]. [Target] now has [+Armor/-Health]. They also now have the status effect of [Burn/etc]. [Target] is [Alive/Weak/Dead]. Please use this information to craft a story of what happened. Only use 2-3 sentences.";

    const string LocationPromptGrammar = "root ::= [A-Za-z]{2,10}";

    //Grammar generated with help from Claude AI.
    const string CharacterPromptGrammar = "root ::= \"Name: \" name \" \" name \" Health: \" health \n" +
    "name ::= [A-Z][a-z]{2,11}\n" + " health ::= [0-9]{2,3}";

    //Grammar generated with help from Claude AI.
    const string AbilityPromptGrammar = "root ::= \"Name: \" name \" Attack: \" attack \" ArmorGiven: \" armor \" StatusEffect_Type: \" setype \n" +
    "name ::= [A-Z][a-z]{2,11}\n" + " attack ::= [0-9]{1,2}\n" + " armor ::= [0-9]{1,2}\n" + " setype ::= [0-3]{1}";

    const string FlavorTextGrammer = "root ::= [A-Za-z.,'!?: ]{1,300}";

    LLMAgent Agent = null;
    LLM _LLM = null;

    string LocationName = "";

    Character Hero = new Character(0, true);

    List<Character> Enemies = new List<Character>();

    GameState State = GameState.Loading;
    const int AbilitiesPerChar = 3;

    Character ChoosingTarget = null;

    bool WaitingForLLM = false;
    public bool WaitingForPlayerToMoveOffText = false;

    [SerializeField] HealthGUIHandler HeroHealthGUI;

    [SerializeField] HealthGUIHandler EnemyOneHealthGUI;
    [SerializeField] HealthGUIHandler EnemyTwoHealthGUI;
    [SerializeField] HealthGUIHandler EnemyThreeHealthGUI;

    int ReceivedInput = 0;

    private void Awake()
    {

        Instance = this;

        _LLM = GetComponent<LLM>();
        //_LLM.SetLora("storybookLoRA.gguf", 0f);

        Agent = GetComponent<LLMUnity.LLMAgent>();
        RandomizeLLMSeed();
    }

    private void Start()
    {
        StartCoroutine(GenerateAllCharacters());
    }

    IEnumerator GenerateAllCharacters()
    {

        Agent.grammar = LocationPromptGrammar;
        Task<string> _Task = Agent.Chat(LocationGenPrompt, null, null, false);

        while (!_Task.IsCompleted) {
            yield return null;
        }

        LocationName = _Task.Result;
        Debug.Log(LocationName);

        Enemies.Add(new Character(0, false));
        Enemies.Add(new Character(0, false));
        Enemies.Add(new Character(0, false));

        yield return GenerateCharacterDetails(true, Hero);
        yield return GenerateCharacterDetails(false, Enemies[0]);
        yield return GenerateCharacterDetails(false, Enemies[1]);
        yield return GenerateCharacterDetails(false, Enemies[2]);

        HeroHealthGUI.SetLinkedCharacter(Hero);
        EnemyOneHealthGUI.SetLinkedCharacter(Enemies[0]);
        EnemyTwoHealthGUI.SetLinkedCharacter(Enemies[1]);
        EnemyThreeHealthGUI.SetLinkedCharacter(Enemies[2]);


        Hero.PrintCharacterDetails();
        Enemies[0].PrintCharacterDetails();
        Enemies[1].PrintCharacterDetails();
        Enemies[2].PrintCharacterDetails();

        Debug.Log("Done Generating.");

        LoadingScreenHandler.Instance.StartFadeOut();

        Agent.grammar = "";

        StartCoroutine(MainGameLoop());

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
        C.Health = int.Parse(Health) * 6; //Artificially bump hero health.
        C.MaxHealth = C.Health;

        bool HasOffensiveAbility = false;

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

            Ability NewAbility = new Ability(AbilityName, int.Parse(Attack), int.Parse(ArmorGiven), StatusEffectType.None);
            
            if (NewAbility.IsOffensive()) {
                HasOffensiveAbility = true;
            } else if (i == AbilitiesPerChar - 1 && !HasOffensiveAbility) {
                
                //Guarantee at least one offensive ability.
                
                string Temp = "";

                Temp = Attack;

                Attack = ArmorGiven;
                ArmorGiven = Temp;

            }

            C.OwnedAbilities.Add(new Ability(AbilityName, int.Parse(Attack), int.Parse(ArmorGiven), (StatusEffectType)int.Parse(String_StatusEffectType)));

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
        Agent.seed = UnityEngine.Random.Range(1, 1000000);
    }

    IEnumerator MainGameLoop()
    {

        Debug.Log("MainGameLoop Starting");

        _LLM.SetLoraWeight("storybookLoRA.gguf", 1f);

        Agent.grammar = FlavorTextGrammer;

        string PreludePrompt = $"You are a fantasy writer describing the start of a battle between fantasy characters. Characters are meeting for the first time before they start fighting. The location of the battle is named {LocationName}. The hero's name is {Hero.Name}. The enemy names are {Enemies[0].Name}, {Enemies[1].Name}, and {Enemies[2].Name}. Write some narration setting the scene.";

        Task<string> _Task = Agent.Chat(PreludePrompt, null, null, false);

        while (!_Task.IsCompleted) {
            yield return null;
        }

        TextUIHandler.Instance.DisplayStorybookText(_Task.Result);

        while (WaitingForPlayerToMoveOffText) {
            yield return null;
        }

        TextUIHandler.Instance.ShowDisableStorybookText(false);

        //_LLM.SetLora("storybookLoRA.gguf");

        bool GameOver = false;

        Debug.Log("MainGameLoop Started");

        do {

            State = GameState.PlayerTurn;

            string PlayerAbilitiesPrintString = "";

            int Counter = 1;

            foreach (Ability A in Hero.OwnedAbilities) {

                PlayerAbilitiesPrintString += $"{Counter}) " + A.GetPrintString() + "\n";

                Counter++;

            }

            Debug.Log(PlayerAbilitiesPrintString);

            do {

                TextUIHandler.Instance.DisplayPlayerAbilityChoiceText(Hero.OwnedAbilities);

                while (WaitingForPlayerToMoveOffText) {
                    yield return null;
                }

                int AbilityChosen = ReceivedInput - 1;

                if (AbilityChosen > -1) {

                    Ability ChosenAbility = Hero.OwnedAbilities[AbilityChosen];
                    Character ChosenTarget = Hero;

                    if (ChosenAbility.IsOffensive()) {

                        ChoosingTarget = null;

                        List<Character> AliveEnemies = new List<Character>();

                        foreach (Character E in Enemies) {
                            if (!E.IsDead()) {
                                AliveEnemies.Add(E);
                            }
                        }

                        TextUIHandler.Instance.DisplayEnemyTargetChoiceText(AliveEnemies);

                        while (WaitingForPlayerToMoveOffText) {
                            yield return null;
                        }

                        ChoosingTarget = AliveEnemies[ReceivedInput - 1];

                        ChosenTarget = ChoosingTarget;

                    }

                    TextUIHandler.Instance.DisplayStorybookText($"{Hero.Name} casts {ChosenAbility.Name} on {ChosenTarget.Name}.");

                    while (WaitingForPlayerToMoveOffText) {
                        yield return null;
                    }

                    TextUIHandler.Instance.InstaSetText("Writing story...");

                    yield return StartCoroutine(CastAbilityOnTarget(ChosenAbility, Hero, ChosenTarget));

                    State = GameState.EnemyTurn;

                }

                yield return null; //wait a frame while waiting for input.

            } while (State == GameState.PlayerTurn);

            if (!IsGameOver()) {

                do {

                    foreach (Character E in Enemies) {

                        if (E.IsDead()) {
                            continue;
                        }

                        int AbilityToUseIndex = UnityEngine.Random.Range(0, E.OwnedAbilities.Count);

                        Ability A = E.OwnedAbilities[AbilityToUseIndex];



                        if (A.IsOffensive()) {

                            TextUIHandler.Instance.DisplayStorybookText($"{E.Name} casts {A.Name} on {Hero.Name}.");

                            while (WaitingForPlayerToMoveOffText) {
                                yield return null;
                            }

                            TextUIHandler.Instance.DisplayStorybookText($"{Hero.Name} takes {A.Attack} damage.");

                            while (WaitingForPlayerToMoveOffText) {
                                yield return null;
                            }

                            TextUIHandler.Instance.InstaSetText("Writing story...");

                            yield return StartCoroutine(CastAbilityOnTarget(A, E, Hero));

                        } else {

                            TextUIHandler.Instance.DisplayStorybookText($"{E.Name} casts {A.Name} on {E.Name}.");

                            while (WaitingForPlayerToMoveOffText) {
                                yield return null;
                            }

                            TextUIHandler.Instance.DisplayStorybookText($"{E.Name} gains {A.Armor} armor.");

                            while (WaitingForPlayerToMoveOffText) {
                                yield return null;
                            }

                            TextUIHandler.Instance.InstaSetText("Writing story...");

                            yield return StartCoroutine(CastAbilityOnTarget(A, E, E));
                        }

                        State = GameState.PlayerTurn;

                    }

                } while (State == GameState.EnemyTurn);

            }

        } while (!IsGameOver());

        TextUIHandler.Instance.DisplayStorybookText($"GAME OVER");

        while (WaitingForPlayerToMoveOffText) {
            yield return null;
        }

        yield return null;

    }

    IEnumerator PlayerChooseTarget()
    {



        ChoosingTarget = null;

        yield return null; // Frame refresh for input

        List<Character> ChoosableEnemies = new List<Character>();

        foreach (Character E in Enemies) {

            if (!E.IsDead()) {
                ChoosableEnemies.Add(E);
            }

        }

        int Counter = 1;

        string ChoiceString = "";

        foreach (Character E in ChoosableEnemies) {

            ChoiceString += $"{Counter}) {E.Name}: Health - {E.Health}.\n";
            Counter++;
        }

        Debug.Log(ChoiceString);

        while (ChoosingTarget == null) {
            
            if (Input.anyKeyDown) {
                for (int i = 1; i <= ChoosableEnemies.Count; i++) {
                    if (Input.GetKeyDown(i.ToString())) {

                        ChoosingTarget = ChoosableEnemies[i - 1];

                    }
                }
            }
            
            yield return null;
        }

    }

    IEnumerator CastAbilityOnTarget(Ability A, Character Caster, Character Target)
    {

        WaitingForLLM = true;

        Target.ApplyAbilityToCharacter(A);

        Agent.grammar = FlavorTextGrammer;

        string AbilityPrompt = PrepareAbilityPrompt(A, Caster, Target);

        Task<string> AbilityFlavorTextTask = Agent.Chat(AbilityPrompt, null, null, false);

        while (!AbilityFlavorTextTask.IsCompleted) {
            yield return null;
        }

        WaitingForLLM = false;

        TextUIHandler.Instance.DisplayStorybookText(AbilityFlavorTextTask.Result);

        while (WaitingForPlayerToMoveOffText) {
            yield return null;
        }

        TextUIHandler.Instance.ShowDisableStorybookText(false);

    }

    string PrepareAbilityPrompt(Ability A, Character Caster, Character Target)
    {

        string DefensiveOffensive = A.Attack > 0 ? "Offensive" : "Defensive";
        string HeroEnemy = Target.IsHero ? "Hero" : "Enemy";

        string StatEffect = A.Attack > 0 ? $"-{A.Attack} Health" : $"+{A.Armor} Armor";

        string StatusEffectString = A.ThisSEType == StatusEffectType.None ? "" : $"They also now have the status effect of {A.ThisSEType.ToString()}. ";

        string CurrentStatusString = Target.Health >= Target.MaxHealth / 2 ? "Alive" : "Weak";

        if (Target.IsDead()) {
            CurrentStatusString = "Dead";
        }

        string ReturnString = $"You are a fantasy writer describing a battle between fantasy characters.Certain abilities are offensive, some are defensive. Some of them have an elemental power. {Caster.Name} cast the spell {A.Name} is a {DefensiveOffensive} spell that was used on {Target.Name}, who is a {HeroEnemy}. {Target.Name} now has {StatEffect}. {StatusEffectString}{Target.Name} is {CurrentStatusString}. Please use this information to craft a story of what happened.";

        Debug.Log(ReturnString);

        return ReturnString;

    }

    bool IsGameOver()
    {

        bool OneEnemyAlive = false;

        foreach (Character E in Enemies) {
            if (!E.IsDead()) {
                OneEnemyAlive = true;
                break;
            }
        }

        return Hero.IsDead() || !OneEnemyAlive;

    }

    public void TextIsDone(int InputChoice = -1)
    {
        WaitingForPlayerToMoveOffText = false;
        ReceivedInput = InputChoice;
    }

}

