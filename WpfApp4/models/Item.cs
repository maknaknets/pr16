namespace WpfApp4.Models
{
    public enum ItemType
    {
        Weapon,
        Armor,
        Potion
    }

    public class Item
    {
        public string Name { get; set; }
        public int Value { get; set; }
        public ItemType Type { get; set; }

        public Item(string name, int value, ItemType type)
        {
            Name = name;
            Value = value;
            Type = type;
        }

        public override string ToString()
        {
            if (Type == ItemType.Weapon)
            {
                return string.Format("{0} (Атака: {1})", Name, Value);
            }
            else if (Type == ItemType.Armor)
            {
                return string.Format("{0} (Защита: {1})", Name, Value);
            }
            else if (Type == ItemType.Potion)
            {
                return string.Format("{0} (Восстанавливает HP)", Name);
            }
            return Name;
        }
    }
}