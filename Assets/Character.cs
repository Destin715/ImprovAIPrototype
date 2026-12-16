using UnityEngine;
using System.Collections.Generic;
using System.Linq.Expressions;

public class Character
{

    public string Name;
    public int Health;
    public int MaxHealth;
    public int CurrentArmor;
    public List<Ability> OwnedAbilities;

    public bool IsHero;

    public List<StatusEffect> CurrentStatusEffects = new List<StatusEffect>();

    public Character(string name, bool Hero, int StartingHealth, List<Ability> StartingAbilities)
    {
        Name = name;
        IsHero = Hero;
        MaxHealth = StartingHealth;
        Health = StartingHealth;
        OwnedAbilities = StartingAbilities;
        CurrentArmor = 0;

        CurrentStatusEffects.Clear();

    }

    public Character(int StartingHealth, bool Hero)
    {
        MaxHealth = StartingHealth;
        Health = StartingHealth;
        IsHero = Hero;
        
        OwnedAbilities = new List<Ability>();
        CurrentArmor = 0;
        Name = "";

        CurrentStatusEffects.Clear();

    }

    public void PrintCharacterDetails()
    {

        string PrintString = $"Character : {Name}, Health: {Health}, CurrentArmor: {CurrentArmor}";

        foreach (Ability AB in OwnedAbilities) {

            PrintString += $"\nAbility Name: {AB.Name}, Ability Attack: {AB.Attack}, Ability Armor {AB.Armor}";

        }

        Debug.Log(PrintString);

    }

    public void AddStatusEffect(ref StatusEffect SE)
    {

        foreach (StatusEffect OwnedSE in CurrentStatusEffects) {

            if (OwnedSE.ThisSEType == SE.ThisSEType) {
                OwnedSE.AddStacks(1);
                return;
            }

        }

        CurrentStatusEffects.Add(SE);
        SE.AddStacks(1);

    }

    public void ApplyAbilityToCharacter(Ability A)
    {

        CurrentArmor += A.Armor;
        TakeDamage(A.Attack);

   
        //TODO StatusEffect

    }

    public void TakeDamage(int Damage)
    {

        int DamageThatArmorAbsorbed = Mathf.Min(CurrentArmor, Damage);

        CurrentArmor -= DamageThatArmorAbsorbed;
        Damage -= DamageThatArmorAbsorbed;

        Health -= Damage;

        Health = Mathf.Clamp(Health, 0, MaxHealth);

    }

    public bool IsDead()
    {
        return Health <= 0;
    }

}