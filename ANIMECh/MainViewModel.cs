using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using ANIMECh.Models;

namespace ANIMECh.ViewModels
{
    public class RaceCount
    {
        public required string Race { get; set; }
        public int Count { get; set; }
    }

    public class LevelCount
    {
        public required string LevelGroup { get; set; }
        public int Count { get; set; }
    }

    public class MainViewModel : INotifyPropertyChanged
    {
        private const string ConnectionString = @"Server=Senko_Doma\SQLEXPRESS;Database=Characters;Integrated Security=True;";

        public ObservableCollection<Character> Characters { get; set; } = new ObservableCollection<Character>();

        private ObservableCollection<Character> filteredCharacters;
        public ObservableCollection<Character> FilteredCharacters
        {
            get => filteredCharacters;
            set
            {
                filteredCharacters = value;
                OnPropertyChanged();
                UpdateCounters(); 
            }
        }

        private ObservableCollection<RaceCount> raceCounts;
        public ObservableCollection<RaceCount> RaceCounts
        {
            get => raceCounts;
            set
            {
                raceCounts = value;
                OnPropertyChanged();
            }
        }

        private ObservableCollection<LevelCount> levelCounts;
        public ObservableCollection<LevelCount> LevelCounts
        {
            get => levelCounts;
            set
            {
                levelCounts = value;
                OnPropertyChanged();
            }
        }

        private Character selectedCharacter;
        public Character SelectedCharacter
        {
            get => selectedCharacter;
            set
            {
                selectedCharacter = value;
                OnPropertyChanged();
                if (selectedCharacter != null)
                {
                    FillFields();
                }
            }
        }

        private string searchText;
        public string SearchText
        {
            get => searchText;
            set
            {
                searchText = value;
                OnPropertyChanged();
            }
        }

        private string selectedSearchField;
        public string SelectedSearchField
        {
            get => selectedSearchField;
            set
            {
                selectedSearchField = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<string> SearchFields { get; set; }

        private string searchStatus;
        public string SearchStatus
        {
            get => searchStatus;
            set
            {
                searchStatus = value;
                OnPropertyChanged();
            }
        }

        private string name;
        public string Name
        {
            get => name;
            set { name = value; OnPropertyChanged(); }
        }

        private string anime;
        public string Anime
        {
            get => anime;
            set { anime = value; OnPropertyChanged(); }
        }

        private string race;
        public string Race
        {
            get => race;
            set { race = value; OnPropertyChanged(); }
        }

        private int level;
        public int Level
        {
            get => level;
            set { level = value; OnPropertyChanged(); }
        }

        public ICommand AddCommand { get; }
        public ICommand UpdateCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand SearchCommand { get; }
        public ICommand ResetSearchCommand { get; }

        public MainViewModel()
        {
            AddCommand = new RelayCommand(_ => AddCharacter(), _ => CanAddUpdate());
            UpdateCommand = new RelayCommand(_ => UpdateCharacter(), _ => CanAddUpdate() && SelectedCharacter != null);
            DeleteCommand = new RelayCommand(_ => DeleteCharacter(), _ => SelectedCharacter != null);
            SearchCommand = new RelayCommand(_ => Search(), _ => !string.IsNullOrWhiteSpace(SearchText));
            ResetSearchCommand = new RelayCommand(_ => ResetSearch());

            SearchFields = new ObservableCollection<string>
            {
                "Все поля",
                "Имя",
                "Аниме",
                "Раса",
                "Уровень"
            };
            SelectedSearchField = "Все поля";

            RaceCounts = new ObservableCollection<RaceCount>();
            LevelCounts = new ObservableCollection<LevelCount>();

            LoadCharacters();
        }

        private bool CanAddUpdate()
        {
            return !string.IsNullOrWhiteSpace(Name) &&
                   !string.IsNullOrWhiteSpace(Anime) &&
                   !string.IsNullOrWhiteSpace(Race) &&
                   Level > 0 && Level <= 100; 
        }

        private void UpdateCounters()
        {
            UpdateRaceCounts();
            UpdateLevelCounts();
        }

        private void UpdateRaceCounts()
        {
            try
            {
                var raceGroups = FilteredCharacters
                    .GroupBy(c => c.Race)
                    .Select(g => new RaceCount { Race = g.Key, Count = g.Count() })
                    .OrderByDescending(r => r.Count)
                    .ThenBy(r => r.Race);

                RaceCounts.Clear();
                foreach (var raceCount in raceGroups)
                {
                    RaceCounts.Add(raceCount);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при подсчете рас: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateLevelCounts()
        {
            try
            {
                var levelGroups = new[]
                {
                    new { LevelGroup = "Уровень 100 (Макс.)", MinLevel = 100, MaxLevel = 100 },
                    new { LevelGroup = "Уровни 99-80", MinLevel = 80, MaxLevel = 99 },
                    new { LevelGroup = "Уровни 79-60", MinLevel = 60, MaxLevel = 79 },
                    new { LevelGroup = "Менее 60", MinLevel = 1, MaxLevel = 59 }
                };

                var counts = levelGroups.Select(group => new LevelCount
                {
                    LevelGroup = group.LevelGroup,
                    Count = FilteredCharacters.Count(c => c.Level >= group.MinLevel && c.Level <= group.MaxLevel)
                }).Where(lc => lc.Count > 0 || lc.LevelGroup == "Уровень 100 (Макс.)" || lc.LevelGroup == "Уровни 99-80" || lc.LevelGroup == "Уровни 79-60" || lc.LevelGroup == "Менее 60");

                LevelCounts.Clear();
                foreach (var levelCount in counts)
                {
                    LevelCounts.Add(levelCount);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при подсчете уровней: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void LoadCharacters()
        {
            try
            {
                Characters.Clear();
                using (SqlConnection conn = new SqlConnection(ConnectionString))
                {
                    string query = "SELECT * FROM Characters";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    conn.Open();
                    SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        Characters.Add(new Character
                        {
                            //DBNull — класс в .NET (System.DBNull), представляющий несуществующее значение в базе данных.
                            //Оператор ?? (null-объединение) — это логический оператор, который используется в некоторых языках программирования для упрощения работы с ситуациями, когда значение переменной может быть null или undefined. Он позволяет задать значение по умолчанию в случае отсутствия исходного значения.
                            Id = reader["Id"] is DBNull ? 0 : (int)reader["Id"],
                            Name = reader["Name"]?.ToString() ?? string.Empty,
                            Anime = reader["Anime"]?.ToString() ?? string.Empty,
                            Race = reader["Race"]?.ToString() ?? string.Empty,
                            Level = reader["Level"] is DBNull ? 0 : (int)reader["Level"]
                        });
                    }
                }
                FilteredCharacters = new ObservableCollection<Character>(Characters);
                SearchStatus = $"Всего персонажей: {Characters.Count}";
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Ошибка базы данных при загрузке персонажей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке персонажей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void Search()
        {
            if (string.IsNullOrWhiteSpace(SearchText))
            {
                ResetSearch();
                return;
            }

            try
            {
                var filtered = Characters.AsEnumerable();
                string searchLower = SearchText.ToLower().Trim();

                switch (SelectedSearchField)
                {
                    case "Имя":
                        filtered = filtered.Where(c => c.Name.ToLower().Contains(searchLower));
                        break;
                    case "Аниме":
                        filtered = filtered.Where(c => c.Anime.ToLower().Contains(searchLower));
                        break;
                    case "Раса":
                        filtered = filtered.Where(c => c.Race.ToLower().Contains(searchLower));
                        break;
                    case "Уровень":
                        if (int.TryParse(SearchText, out int levelSearch))
                        {
                            filtered = filtered.Where(c => c.Level == levelSearch);
                        }
                        else
                        {
                            SearchStatus = "Ошибка: для поиска по уровню введите число";
                            return;
                        }
                        break;
                    default:
                        filtered = filtered.Where(c =>
                            c.Name.ToLower().Contains(searchLower) ||
                            c.Anime.ToLower().Contains(searchLower) ||
                            c.Race.ToLower().Contains(searchLower) ||
                            c.Level.ToString().Contains(searchLower));
                        break;
                }

                FilteredCharacters = new ObservableCollection<Character>(filtered);
                SearchStatus = $"Найдено персонажей: {FilteredCharacters.Count} из {Characters.Count}";

                if (FilteredCharacters.Count == 0)
                {
                    MessageBox.Show("По вашему запросу ничего не найдено.", "Результат поиска",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при поиске: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void ResetSearch()
        {
            SearchText = "";
            FilteredCharacters = new ObservableCollection<Character>(Characters);
            SearchStatus = $"Всего персонажей: {Characters.Count}";
            SelectedSearchField = "Все поля";
        }

        public void AddCharacter()
        {
            if (!ValidateCharacter("добавления"))
                return;

            if (Level > 100)
            {
                MessageBox.Show("Максимальный уровень персонажа - 100", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(ConnectionString))
                {
                    string query = "INSERT INTO Characters (Name, Anime, Race, Level) VALUES (@Name, @Anime, @Race, @Level)";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Name", Name.Trim());
                    cmd.Parameters.AddWithValue("@Anime", Anime.Trim());
                    cmd.Parameters.AddWithValue("@Race", Race.Trim());
                    cmd.Parameters.AddWithValue("@Level", Level);
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
                LoadCharacters();
                ClearFields();
                MessageBox.Show("Персонаж успешно добавлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Ошибка базы данных при добавлении персонажа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении персонажа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void UpdateCharacter()
        {
            if (SelectedCharacter == null)
            {
                MessageBox.Show("Выберите персонажа для редактирования", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!ValidateCharacter("обновления"))
                return;

            if (Level > 100)
            {
                MessageBox.Show("Максимальный уровень персонажа - 100", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(ConnectionString))
                {
                    string query = "UPDATE Characters SET Name=@Name, Anime=@Anime, Race=@Race, Level=@Level WHERE Id=@Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Name", Name.Trim());
                    cmd.Parameters.AddWithValue("@Anime", Anime.Trim());
                    cmd.Parameters.AddWithValue("@Race", Race.Trim());
                    cmd.Parameters.AddWithValue("@Level", Level);
                    cmd.Parameters.AddWithValue("@Id", SelectedCharacter.Id);
                    conn.Open();
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected == 0)
                    {
                        MessageBox.Show("Персонаж не найден для обновления", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                    else
                    {
                        LoadCharacters();
                        ClearFields();
                        MessageBox.Show("Персонаж успешно обновлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Ошибка базы данных при обновлении персонажа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при обновлении персонажа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void DeleteCharacter()
        {
            if (SelectedCharacter == null)
            {
                MessageBox.Show("Выберите персонажа для удаления", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Вы действительно хотите удалить персонажа '{SelectedCharacter.Name}'?",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (SqlConnection conn = new SqlConnection(ConnectionString))
                {
                    string query = "DELETE FROM Characters WHERE Id=@Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Id", SelectedCharacter.Id);
                    conn.Open();
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected == 0)
                    {
                        MessageBox.Show("Персонаж не найден для удаления", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                    else
                    {
                        LoadCharacters();
                        ClearFields();
                        MessageBox.Show("Персонаж успешно удален!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Ошибка базы данных при удалении персонажа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении персонажа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateCharacter(string action)
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                MessageBox.Show("Пожалуйста, введите имя персонажа", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (string.IsNullOrWhiteSpace(Anime))
            {
                MessageBox.Show("Пожалуйста, введите название аниме", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (string.IsNullOrWhiteSpace(Race))
            {
                MessageBox.Show("Пожалуйста, введите расу персонажа", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (Level <= 0)
            {
                MessageBox.Show("Пожалуйста, введите корректный уровень (число от 1 до 100)", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (Name.Trim().Length < 2)
            {
                MessageBox.Show("Имя персонажа должно содержать не менее 2 символов", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (Anime.Trim().Length < 2)
            {
                MessageBox.Show("Название аниме должно содержать не менее 2 символов", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        public void FillFields()
        {
            if (SelectedCharacter != null)
            {
                Name = SelectedCharacter.Name;
                Anime = SelectedCharacter.Anime;
                Race = SelectedCharacter.Race;
                Level = SelectedCharacter.Level;
            }
        }

        private void ClearFields()
        {
            Name = "";
            Anime = "";
            Race = "";
            Level = 0;
            SelectedCharacter = null;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action<object> _execute;
        private readonly Func<object, bool> _canExecute;

        public RelayCommand(Action<object> execute, Func<object, bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter)
        {
            return _canExecute == null || _canExecute(parameter);
        }

        public void Execute(object parameter)
        {
            _execute(parameter);
        }

        public event EventHandler? CanExecuteChanged  
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }
    }
    }
