using System;
using System.Windows;
using System.Windows.Media;
using WpfApp4.Core;
using WpfApp4.Models;

namespace WpfApp4
{
    public partial class MainWindow : Window
    {
        private GameLogic _game;
        private Item _pendingItem;
        private bool _isDonated;
        private bool _gameActuallyOver;
        private bool _waitingForDonate;

        public MainWindow()
        {
            InitializeComponent();
            InitializeGame();
        }

        private void InitializeGame()
        {
            _game = new GameLogic();
            _isDonated = false;
            _gameActuallyOver = false;
            _waitingForDonate = false;

            _game.OnLogMessage += AddLogMessage;
            _game.OnGameStateChanged += UpdateGameState;
            _game.OnPlayerTurn += OnPlayerTurnHandler;
            _game.OnEnemyTurn += OnEnemyTurnHandler;
            _game.OnGameOver += OnGameOverHandler;
            _game.OnItemDecision += OnItemDecisionHandler;
        }

        private void StartGame_Click(object sender, RoutedEventArgs e)
        {
            StartMenu.Visibility = Visibility.Collapsed;
            GameInterface.Visibility = Visibility.Visible;
            _game.ResetGame();
            _isDonated = false;
            _gameActuallyOver = false;
            _waitingForDonate = false;
            _game.NextFloor();
        }

        private void RestartGame_Click(object sender, RoutedEventArgs e)
        {
            GameOverScreen.Visibility = Visibility.Collapsed;
            GameInterface.Visibility = Visibility.Visible;
            InitializeGame();
            _game.ResetGame();
            _game.NextFloor();
        }

        private void AddLogMessage(string message)
        {
            Dispatcher.Invoke(new Action(delegate
            {
                LogText.Text += message + "\n";
                LogScroll.ScrollToEnd();
            }));
        }

        private void UpdateGameState()
        {
            Dispatcher.Invoke(new Action(delegate
            {
                if (_waitingForDonate)
                    return; // Не обновляем состояние во время ожидания доната

                FloorText.Text = _game.CurrentFloor.ToString();

                int currentHP = Math.Max(0, _game.Player.HP);
                int hpPercent = (int)((double)currentHP / _game.Player.MaxHP * 100);
                hpPercent = Math.Max(0, Math.Min(100, hpPercent));

                HealthBar.Width = 300 * hpPercent / 100;
                HealthText.Text = string.Format("{0}/{1}", _game.Player.HP, _game.Player.MaxHP);

                if (hpPercent > 60)
                {
                    HealthBar.Background = new SolidColorBrush(Color.FromRgb(78, 204, 163));
                }
                else if (hpPercent > 30)
                {
                    HealthBar.Background = new SolidColorBrush(Color.FromRgb(255, 215, 0));
                }
                else
                {
                    HealthBar.Background = new SolidColorBrush(Color.FromRgb(233, 69, 96));
                }

                WeaponText.Text = string.Format("{0} (Атака: {1})", _game.Player.Weapon.Name, _game.Player.Weapon.Value);
                ArmorText.Text = string.Format("{0} (Защита: {1})", _game.Player.Armor.Name, _game.Player.Armor.Value);

                if (_game.Player.IsFrozen)
                {
                    EffectsText.Text = "Заморожен";
                    EffectsText.Foreground = new SolidColorBrush(Color.FromRgb(0, 191, 255));
                }
                else
                {
                    EffectsText.Text = "Нет";
                    EffectsText.Foreground = new SolidColorBrush(Color.FromRgb(78, 204, 163));
                }

                if (_game.InCombat)
                {
                    StatusText.Text = "В БОЮ";
                    StatusText.Foreground = new SolidColorBrush(Color.FromRgb(233, 69, 96));
                }
                else
                {
                    StatusText.Text = "Исследование";
                    StatusText.Foreground = new SolidColorBrush(Color.FromRgb(255, 215, 0));
                }

                EnemyDisplay.Visibility = Visibility.Collapsed;
                ChestDisplay.Visibility = Visibility.Collapsed;
                CombatControls.Visibility = Visibility.Collapsed;
                ItemDecisionPanel.Visibility = Visibility.Collapsed;

                if (_game.InCombat && _game.CurrentEnemies.Count > 0)
                {
                    ShowEnemies();
                    CombatControls.Visibility = Visibility.Visible;

                    if (_game.Player.IsFrozen)
                    {
                        AttackButton.Visibility = Visibility.Collapsed;
                        DefendButton.Visibility = Visibility.Collapsed;
                        SkipTurnButton.Visibility = Visibility.Visible;
                    }
                    else
                    {
                        AttackButton.Visibility = Visibility.Visible;
                        DefendButton.Visibility = Visibility.Visible;
                        SkipTurnButton.Visibility = Visibility.Collapsed;
                    }
                }
                else if (!_game.InCombat)
                {
                    ChestDisplay.Visibility = Visibility.Visible;
                }
            }));
        }

        private void ShowEnemies()
        {
            if (_game.CurrentEnemies.Count == 0) return;

            EnemyDisplay.Visibility = Visibility.Visible;

            Enemy enemy = null;
            foreach (Enemy e in _game.CurrentEnemies)
            {
                if (e.IsAlive())
                {
                    enemy = e;
                    break;
                }
            }

            if (enemy != null)
            {
                string bossMark = enemy.IsBoss ? " [BOSS]" : "";
                EnemyNameText.Text = enemy.Name + bossMark;
                EnemyStatsText.Text = string.Format("HP: {0}/{1} | Атака: {2} | Защита: {3}",
                    enemy.HP, enemy.MaxHP, enemy.Attack, enemy.Defense);

                if (enemy.IsBoss)
                {
                    EnemyNameText.Foreground = new SolidColorBrush(Color.FromRgb(255, 215, 0));
                }
                else
                {
                    EnemyNameText.Foreground = new SolidColorBrush(Color.FromRgb(233, 69, 96));
                }
            }
        }

        private void OnPlayerTurnHandler()
        {
            UpdateCombatControls(true);
        }

        private void OnEnemyTurnHandler()
        {
            UpdateCombatControls(false);
        }

        private void UpdateCombatControls(bool isPlayerTurn)
        {
            Dispatcher.Invoke(new Action(delegate
            {
                if (_waitingForDonate || _gameActuallyOver)
                {
                    AttackButton.IsEnabled = false;
                    DefendButton.IsEnabled = false;
                    SkipTurnButton.IsEnabled = false;
                    AttackButton.Visibility = Visibility.Collapsed;
                    DefendButton.Visibility = Visibility.Collapsed;
                    SkipTurnButton.Visibility = Visibility.Collapsed;
                    return;
                }

                bool isFrozen = _game.Player.IsFrozen;

                if (isFrozen)
                {
                    // Если заморожен - показываем ТОЛЬКО кнопку пропуска хода
                    AttackButton.Visibility = Visibility.Collapsed;
                    DefendButton.Visibility = Visibility.Collapsed;
                    SkipTurnButton.Visibility = Visibility.Visible;

                    AttackButton.IsEnabled = false;
                    DefendButton.IsEnabled = false;
                    SkipTurnButton.IsEnabled = isPlayerTurn;
                }
                else
                {
                    // Если НЕ заморожен - показываем Атаку и Защиту
                    AttackButton.Visibility = Visibility.Visible;
                    DefendButton.Visibility = Visibility.Visible;
                    SkipTurnButton.Visibility = Visibility.Collapsed;

                    AttackButton.IsEnabled = isPlayerTurn;
                    DefendButton.IsEnabled = isPlayerTurn;
                    SkipTurnButton.IsEnabled = false;
                }

                if (isFrozen && isPlayerTurn)
                {
                    AddLogMessage("Вы заморожены! Нажмите 'Пропустить ход' чтобы продолжить.");
                }
            }));
        }

        private void OnGameOverHandler(bool won)
        {
            Dispatcher.Invoke(new Action(delegate
            {
                if (_gameActuallyOver)
                    return;

                // Показываем экран доната когда HP=0
                _waitingForDonate = true;
                FinalStatsText.Text = string.Format("Достигнут этаж: {0}", _game.CurrentFloor);
                DeathMessageText.Text = "Ваш персонаж погиб. Вы можете задонатить Ковалевскому для продолжения игры или отказаться.";
                GameInterface.Visibility = Visibility.Collapsed;
                GameOverScreen.Visibility = Visibility.Visible;
            }));
        }

        private void OnItemDecisionHandler(Item newItem)
        {
            _pendingItem = newItem;
            ItemDecisionText.Text = newItem.ToString();
            ItemDecisionPanel.Visibility = Visibility.Visible;
        }

        private void Attack_Click(object sender, RoutedEventArgs e)
        {
            if (!_gameActuallyOver && !_waitingForDonate)
                _game.PlayerAttack();
        }

        private void Defend_Click(object sender, RoutedEventArgs e)
        {
            if (!_gameActuallyOver && !_waitingForDonate)
                _game.PlayerDefend();
        }

        private void SkipTurn_Click(object sender, RoutedEventArgs e)
        {
            if (_gameActuallyOver || _waitingForDonate)
                return;

            // Принудительно пропускаем ход
            _game.SkipTurn();
        }

        private void DonateToKovalsky_Click(object sender, RoutedEventArgs e)
        {
            if (_isDonated)
            {
                MessageBox.Show("Вы уже задонатили Ковалевскому в этой игре!",
                    "Ковалевский доволен",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                "Вы уверены, что хотите задонатить Ковалевскому?\n\n" +
                "Эффект доната: +50 HP\n" +
                "Текущее HP: " + _game.Player.HP + "\n" +
                "После доната: " + Math.Min(_game.Player.HP + 50, _game.Player.MaxHP) + " HP\n\n" +
                "Ковалевский благодарит вас за поддержку!",

                "Подтверждение доната Ковалевскому",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                int oldHP = _game.Player.HP;
                _game.Player.HP = Math.Min(_game.Player.HP + 50, _game.Player.MaxHP);
                int healedAmount = _game.Player.HP - oldHP;

                _isDonated = true;
                _waitingForDonate = false;
                _gameActuallyOver = false;

                AddLogMessage(string.Format("\nКовалевский получил ваш донат и исцелил вас на {0} HP!", healedAmount));
                AddLogMessage("Ковалевский: 'Спасибо за поддержку! Теперь вы можете продолжить!'");

                MessageBox.Show(
                    string.Format("Донат успешно отправлен Ковалевскому!\n\n" +
                    "Вы получили +{0} HP\n" +
                    "Текущее здоровье: {1}/{2}\n\n" +
                    "Игра продолжается!",
                    healedAmount, _game.Player.HP, _game.Player.MaxHP),

                    "Донат принят!",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                GameOverScreen.Visibility = Visibility.Collapsed;
                GameInterface.Visibility = Visibility.Visible;

                // Принудительно обновляем ВСЕ состояние игры
                Dispatcher.Invoke(new Action(delegate
                {
                    // Обновляем HP
                    int currentHP = Math.Max(0, _game.Player.HP);
                    int hpPercent = (int)((double)currentHP / _game.Player.MaxHP * 100);
                    hpPercent = Math.Max(0, Math.Min(100, hpPercent));
                    HealthBar.Width = 300 * hpPercent / 100;
                    HealthText.Text = string.Format("{0}/{1}", _game.Player.HP, _game.Player.MaxHP);

                    // Сбрасываем флаг ожидания доната в игре
                    _waitingForDonate = false;

                    // Продолжаем бой - НЕ вызываем NextFloor()!
                    if (_game.InCombat && _game.CurrentEnemies.Count > 0)
                    {
                        // Показываем врагов
                        ShowEnemies();
                        CombatControls.Visibility = Visibility.Visible;

                        // Обновляем кнопки - включаем их!
                        AttackButton.Visibility = Visibility.Visible;
                        DefendButton.Visibility = Visibility.Visible;
                        SkipTurnButton.Visibility = Visibility.Collapsed;

                        AttackButton.IsEnabled = true;
                        DefendButton.IsEnabled = true;
                        SkipTurnButton.IsEnabled = false;

                        // Устанавливаем что сейчас ход игрока
                        _game.IsPlayerTurn = true;

                        AddLogMessage("\nБой продолжается! Ваш ход.");
                    }
                    else
                    {
                        // Если боя не было, переходим на следующий этаж
                        _game.NextFloor();
                    }
                }));
            }
        }

        private void DeclineDonation_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult result = MessageBox.Show(
                "Вы уверены, что хотите отказаться от доната?\n\n" +
                "Игра будет завершена без возможности продолжения.",

                "Подтверждение отказа",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                // ТОЛЬКО ЗДЕСЬ игра действительно заканчивается!
                _gameActuallyOver = true;
                _waitingForDonate = false;
                DeathMessageText.Text = "Вы отказались от доната. Игра завершена.";
                FinalStatsText.Text = string.Format("Достигнут этаж: {0}", _game.CurrentFloor);

                // Отключаем все кнопки
                AttackButton.IsEnabled = false;
                DefendButton.IsEnabled = false;
                SkipTurnButton.IsEnabled = false;
            }
        }

        private void OpenChest_Click(object sender, RoutedEventArgs e)
        {
            if (!_gameActuallyOver && !_waitingForDonate)
                _game.OpenChest();
        }

        private void TakeItem_Click(object sender, RoutedEventArgs e)
        {
            if (!_gameActuallyOver && !_waitingForDonate && _pendingItem != null)
            {
                _game.EquipNewItem(_pendingItem);
                _pendingItem = null;
            }
        }

        private void SkipItem_Click(object sender, RoutedEventArgs e)
        {
            if (!_gameActuallyOver && !_waitingForDonate)
            {
                _pendingItem = null;
                ItemDecisionPanel.Visibility = Visibility.Collapsed;
                _game.NextFloor();
            }
        }
    }
}