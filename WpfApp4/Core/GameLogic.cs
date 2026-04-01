using System;
using System.Collections.Generic;
using WpfApp4.Models;

namespace WpfApp4.Core
{
    public class GameLogic
    {
        private Random _random;
        private Player _player;
        private List<Enemy> _currentEnemies;
        private int _currentFloor;
        private bool _isPlayerTurn;
        private bool _gameOver;

        public Player Player
        {
            get { return _player; }
        }

        public List<Enemy> CurrentEnemies
        {
            get { return _currentEnemies; }
        }

        public int CurrentFloor
        {
            get { return _currentFloor; }
        }

        public bool IsPlayerTurn
        {
            get { return _isPlayerTurn; }
            set { _isPlayerTurn = value; }  // Добавьте это!
        }

        public bool GameOver
        {
            get { return _gameOver; }
        }

        public bool InCombat { get; private set; }

        public event Action<string> OnLogMessage;
        public event Action OnGameStateChanged;
        public event Action OnPlayerTurn;
        public event Action OnEnemyTurn;
        public event Action<bool> OnGameOver;
        public event Action<Item> OnItemDecision;

        public GameLogic()
        {
            _random = new Random();
            _currentEnemies = new List<Enemy>();
            ResetGame();
        }

        public void ResetGame()
        {
            _player = new Player();
            _currentFloor = 0;
            _gameOver = false;
            InCombat = false;
            _currentEnemies.Clear();
            _isPlayerTurn = true;

            Log("Игра началась! Добро пожаловать в кипфин!");
            RaiseGameStateChanged();
        }

        public void NextFloor()
        {
            if (_gameOver) return;

            _currentFloor++;
            Log(string.Format("\n=== Этаж {0} ===", _currentFloor));

            if (_currentFloor % 10 == 0)
            {
                SpawnBoss();
            }
            else
            {
                SpawnRandomEvent();
            }

            RaiseGameStateChanged();
        }

        private void SpawnRandomEvent()
        {
            if (_random.NextDouble() < 0.5)
            {
                SpawnEnemies();
            }
            else
            {
                SpawnChest();
            }
        }

        private void SpawnEnemies()
        {
            _currentEnemies.Clear();

            Enemy enemy = CreateRandomEnemy();
            _currentEnemies.Add(enemy);
            Log(string.Format("Появился враг: {0} (HP: {1}, Атака: {2})",
                enemy.Name, enemy.HP, enemy.Attack));

            InCombat = true;
            _isPlayerTurn = true;
            RaisePlayerTurn();
        }

        private void SpawnBoss()
        {
            _currentEnemies.Clear();
            Enemy boss = CreateBoss();
            _currentEnemies.Add(boss);

            Log(string.Format("\nБОСС ПОЯВИЛСЯ: {0}!", boss.Name));
            Log(string.Format("HP: {0}, Атака: {1}, Защита: {2}",
                boss.HP, boss.Attack, boss.Defense));

            InCombat = true;
            _isPlayerTurn = true;
            RaisePlayerTurn();
        }

        private Enemy CreateRandomEnemy()
        {
            int type = _random.Next(3);
            if (type == 0)
            {
                return new Enemy("Гоблин", 30, 12, 3, 0.2, 0, false, EnemyType.Goblin);
            }
            else if (type == 1)
            {
                return new Enemy("Скелет", 40, 10, 5, 0, 0, true, EnemyType.Skeleton);
            }
            else
            {
                return new Enemy("Маг", 25, 15, 2, 0, 0.15, false, EnemyType.Mage);
            }
        }

        private Enemy CreateBoss()
        {
            int type = _random.Next(4);
            if (type == 0)
            {
                return CreateBoss("ВВГ", 60, 18, 4, 0.3, 0, false, EnemyType.Goblin, BossType.VVG);
            }
            else if (type == 1)
            {
                return CreateBoss("Ковальский", 100, 13, 7, 0, 0, true, EnemyType.Skeleton, BossType.Kovalsky);
            }
            else if (type == 2)
            {
                return CreateBoss("Архимаг C++", 45, 24, 2, 0, 0.25, false, EnemyType.Mage, BossType.Archimage);
            }
            else
            {
                return CreateBoss("Пестов С--", 52, 22, 3, 0, 0.30, true, EnemyType.Skeleton, BossType.Pestov);
            }
        }

        private Enemy CreateBoss(string name, int hp, int attack, int defense,
            double critChance, double freezeChance, bool ignoreDefense,
            EnemyType type, BossType bossType)
        {
            Enemy boss = new Enemy(name, hp, attack, defense, critChance, freezeChance, ignoreDefense, type);
            boss.IsBoss = true;
            boss.BossType = bossType;
            return boss;
        }

        private void SpawnChest()
        {
            InCombat = false;
            Log("\nВы нашли сундук!");
            RaiseGameStateChanged();
        }

        public void OpenChest()
        {
            if (!InCombat)
            {
                int type = _random.Next(3);

                if (type == 0)
                {
                    _player.Heal();
                    Log("Найдено лечебное зелье! HP восстановлено полностью.");
                    NextFloor();
                }
                else if (type == 1)
                {
                    Item newWeapon = new Item(
                        string.Format("Меч +{0}", _random.Next(5, 16)),
                        _random.Next(5, 16),
                        ItemType.Weapon);
                    Log(string.Format("Найдено оружие: {0} (Атака: {1})", newWeapon.Name, newWeapon.Value));
                    Log(string.Format("Текущее оружие: {0} (Атака: {1})", _player.Weapon.Name, _player.Weapon.Value));
                    RaiseGameStateChanged();
                    RaiseItemDecision(newWeapon);
                }
                else
                {
                    Item newArmor = new Item(
                        string.Format("Доспехи +{0}", _random.Next(3, 11)),
                        _random.Next(3, 11),
                        ItemType.Armor);
                    Log(string.Format("Найдены доспехи: {0} (Защита: {1})", newArmor.Name, newArmor.Value));
                    Log(string.Format("Текущие доспехи: {0} (Защита: {1})", _player.Armor.Name, _player.Armor.Value));
                    RaiseGameStateChanged();
                    RaiseItemDecision(newArmor);
                }
            }
        }

        public void EquipNewItem(Item newItem)
        {
            if (newItem.Type == ItemType.Weapon)
            {
                _player.EquipWeapon(newItem);
                Log(string.Format("Экипировано: {0}", newItem.Name));
            }
            else if (newItem.Type == ItemType.Armor)
            {
                _player.EquipArmor(newItem);
                Log(string.Format("Экипировано: {0}", newItem.Name));
            }

            NextFloor();
        }

        public void PlayerAttack()
        {
            if (!InCombat || !_isPlayerTurn || _player.IsFrozen) return;

            _player.IsDefending = false;
            Log("\nВы атакуете!");

            foreach (Enemy enemy in _currentEnemies)
            {
                if (enemy.IsAlive())
                {
                    int damage = Math.Max(1, _player.GetAttackDamage() - enemy.Defense);
                    enemy.TakeDamage(damage);
                    Log(string.Format("Вы нанесли {0} урона {1}. HP врага: {2}",
                        damage, enemy.Name, enemy.HP));

                    if (!enemy.IsAlive())
                    {
                        Log(string.Format("{0} повержен!", enemy.Name));
                    }
                }
            }

            CheckCombatEnd();

            if (InCombat)
            {
                _isPlayerTurn = false;
                RaiseEnemyTurn();
                System.Threading.Tasks.Task.Delay(500).ContinueWith(new Action<System.Threading.Tasks.Task>(OnEnemyAttackCompleted));
            }
        }

        private void OnEnemyAttackCompleted(System.Threading.Tasks.Task t)
        {
            EnemyTurn();
        }

        public void PlayerDefend()
        {
            if (!InCombat || !_isPlayerTurn || _player.IsFrozen) return;

            _player.IsDefending = true;
            Log("\nВы перешли в защитную стойку (40% шанс уклонения)");

            _isPlayerTurn = false;
            RaiseEnemyTurn();
            System.Threading.Tasks.Task.Delay(500).ContinueWith(new Action<System.Threading.Tasks.Task>(OnEnemyAttackCompleted));
        }

        private void EnemyTurn()
        {
            if (!InCombat || _gameOver) return;

            if (_player.IsFrozen)
            {
                Log("\nВы заморожены и пропускаете ход!");
                _player.IsFrozen = false;
                _isPlayerTurn = true;
                RaisePlayerTurn();
                return;
            }

            foreach (Enemy enemy in _currentEnemies)
            {
                if (enemy.IsAlive())
                {
                    EnemyAttack(enemy);
                }
            }

            // Проверяем, закончилось ли HP
            if (_player.HP <= 0)
            {
                _player.HP = 0; // Устанавливаем в 0, не отрицательное

                // НЕ завершаем игру, а только сообщаем о необходимости доната
                Log("\nВаше здоровье закончилось! Требуется донат Ковалевскому для продолжения.");

                // Показываем экран доната через событие
                RaiseGameOver(false);
                return; // Выходим, не устанавливая _gameOver = true
            }
            else
            {
                _isPlayerTurn = true;
                RaisePlayerTurn();
            }

            RaiseGameStateChanged();
        }
        private void EnemyAttack(Enemy enemy)
        {
            if (_player.IsDefending && _random.NextDouble() < 0.4)
            {
                Log(string.Format("{0} атакует, но вы уклонились!", enemy.Name));
                return;
            }

            int damage = enemy.Attack;

            if (enemy.CritChance > 0 && _random.NextDouble() < enemy.CritChance)
            {
                damage *= 2;
                Log(string.Format("{0} нанёс критический урон!", enemy.Name));
            }

            if (!enemy.IgnoreDefense)
            {
                int minBlock = (int)(_player.GetDefenseValue() * 0.7);
                int blockAmount = _random.Next(minBlock, _player.GetDefenseValue() + 1);
                damage = Math.Max(0, damage - blockAmount);
                if (blockAmount > 0)
                {
                    Log(string.Format("Ваши доспехи заблокировали {0} урона", blockAmount));
                }
            }
            else
            {
                Log(string.Format("{0} игнорирует вашу защиту!", enemy.Name));
            }

            _player.HP -= damage;
            Log(string.Format("{0} нанёс {1} урона. Ваше HP: {2}/{3}",
                enemy.Name, damage, _player.HP, _player.MaxHP));

            if (enemy.FreezeChance > 0 && _random.NextDouble() < enemy.FreezeChance)
            {
                _player.IsFrozen = true;
                Log(string.Format("{0} заморозил вас! Вы пропустите следующий ход.", enemy.Name));
            }
        }

        private void CheckCombatEnd()
        {
            bool allDead = true;
            foreach (Enemy enemy in _currentEnemies)
            {
                if (enemy.IsAlive())
                {
                    allDead = false;
                    break;
                }
            }

            if (allDead)
            {
                InCombat = false;
                _currentEnemies.Clear();
                Log("\nВсе враги повержены!");
                System.Threading.Tasks.Task.Delay(1000).ContinueWith(new Action<System.Threading.Tasks.Task>(OnCombatEndCompleted));
            }
        }

        private void OnCombatEndCompleted(System.Threading.Tasks.Task t)
        {
            NextFloor();
        }

        public void SkipTurn()
        {
            if (!InCombat || _gameOver) return;

            // Если заморожены, то снимаем заморозку
            if (_player.IsFrozen)
            {
                _player.IsFrozen = false;
                Log("\nДействие заморозки закончилось.");
            }

            _player.IsDefending = false;
            _isPlayerTurn = false;
            RaiseEnemyTurn();
            System.Threading.Tasks.Task.Delay(500).ContinueWith(new Action<System.Threading.Tasks.Task>(OnEnemyAttackCompleted));
        }

        private void Log(string message)
        {
            if (OnLogMessage != null)
            {
                OnLogMessage(message);
            }
        }

        private void RaiseGameStateChanged()
        {
            if (OnGameStateChanged != null)
            {
                OnGameStateChanged();
            }
        }

        private void RaisePlayerTurn()
        {
            if (OnPlayerTurn != null)
            {
                OnPlayerTurn();
            }
        }

        private void RaiseEnemyTurn()
        {
            if (OnEnemyTurn != null)
            {
                OnEnemyTurn();
            }
        }

        private void RaiseGameOver(bool won)
        {
            if (OnGameOver != null)
            {
                OnGameOver(won);
            }
        }

        private void RaiseItemDecision(Item item)
        {
            if (OnItemDecision != null)
            {
                OnItemDecision(item);
            }
        }
    }
}