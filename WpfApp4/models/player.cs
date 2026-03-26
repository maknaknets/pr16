using System;

namespace WpfApp4.Models
{
    public class Player
    {
        public int HP { get; set; }
        public int MaxHP { get; set; }
        public Item Weapon { get; set; }
        public Item Armor { get; set; }
        public bool IsFrozen { get; set; }
        public bool IsDefending { get; set; }

        public Player()
        {
            MaxHP = 100;
            HP = MaxHP;
            Weapon = new Item("Ржавый меч", 10, ItemType.Weapon);
            Armor = new Item("Старая куртка", 5, ItemType.Armor);
            IsFrozen = false;
            IsDefending = false;
        }

        public void EquipWeapon(Item newWeapon)
        {
            Weapon = newWeapon;
        }

        public void EquipArmor(Item newArmor)
        {
            Armor = newArmor;
        }

        public void Heal()
        {
            HP = MaxHP;
        }

        public int GetAttackDamage()
        {
            return Weapon.Value;
        }

        public int GetDefenseValue()
        {
            return Armor.Value;
        }
    }
}