using System;

namespace WpfApp4.Models
{
    public enum EnemyType
    {
        Goblin,
        Skeleton,
        Mage
    }

    public enum BossType
    {
        None,
        VVG,
        Kovalsky,
        Archimage,
        Pestov
    }

    public class Enemy
    {
        public string Name { get; set; }
        public int HP { get; set; }
        public int MaxHP { get; set; }
        public int Attack { get; set; }
        public int Defense { get; set; }
        public double CritChance { get; set; }
        public double FreezeChance { get; set; }
        public bool IgnoreDefense { get; set; }
        public EnemyType Type { get; set; }
        public BossType BossType { get; set; }
        public bool IsBoss { get; set; }

        public Enemy(string name, int hp, int attack, int defense,
            double critChance, double freezeChance,
            bool ignoreDefense, EnemyType type)
        {
            Name = name;
            MaxHP = hp;
            HP = hp;
            Attack = attack;
            Defense = defense;
            CritChance = critChance;
            FreezeChance = freezeChance;
            IgnoreDefense = ignoreDefense;
            Type = type;
            IsBoss = false;
            BossType = BossType.None;
        }

        public void TakeDamage(int damage)
        {
            HP = Math.Max(0, HP - damage);
        }

        public bool IsAlive()
        {
            return HP > 0;
        }
    }
}