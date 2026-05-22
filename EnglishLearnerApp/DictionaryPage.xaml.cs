using EnglishLearnerApp.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.Remoting.Contexts;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml.Linq;

namespace EnglishLearnerApp.Views
{
    public partial class DictionaryPage : Page
    {
        private ObservableCollection<WordItem> _allWords = new ObservableCollection<WordItem>();

        private List<WordItem> _currentRoundWords = new List<WordItem>();
        private List<WordItem> _mistakesList = new List<WordItem>();

        private int _currentCardIndex = -1;
        private bool _isCardFlipped = false;
        private int _totalInCurrentRound = 0;
        private int _processedInRound = 0;
        private int _goodCount = 0;
        private int _badCount = 0;

        private MediaPlayer _audioPlayer = new MediaPlayer();
        private static readonly HttpClient _httpClient = new HttpClient();
        private readonly string _dictPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dictionary.json");

        public DictionaryPage()
        {
            InitializeComponent();
            LoadDictionary();
        }

        private void LoadDictionary()
        {
            try
            {
                if (File.Exists(_dictPath))
                {
                    string json = File.ReadAllText(_dictPath);
                    var words = JsonConvert.DeserializeObject<List<WordItem>>(json) ?? new List<WordItem>();

                    _allWords = new ObservableCollection<WordItem>(words);
                    WordsListBox.ItemsSource = _allWords;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки словаря: {ex.Message}");
            }
        }

        private void SaveDictionary()
        {
            try
            {
                string json = JsonConvert.SerializeObject(_allWords.ToList(), Formatting.Indented);
                File.WriteAllText(_dictPath, json);
            }
            catch { }
        }


        private void StartTraining_Click(object sender, RoutedEventArgs e)
        {
            if (_allWords.Count == 0)
            {
                MessageBox.Show("Ваш словарь пуст. Добавьте слова во время чтения книг!", "Инфо", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            HeaderPanel.Visibility = Visibility.Collapsed;
            NormalModeGrid.Visibility = Visibility.Collapsed;
            TrainingModeGrid.Visibility = Visibility.Visible;

            _currentRoundWords = _allWords.OrderBy(x => Guid.NewGuid()).ToList();
            _mistakesList.Clear();

            _goodCount = 0;
            _badCount = 0;

            InitNewRound();
        }

        private void InitNewRound()
        {
            _totalInCurrentRound = _currentRoundWords.Count;
            _processedInRound = 0;
            _currentCardIndex = 0;

            CardTrainingControlsPanel.Visibility = Visibility.Visible;
            RoundEndMenuPanel.Visibility = Visibility.Collapsed;
            ExitTrainingButton.Visibility = Visibility.Visible;

            ShowCard();
        }

        private void ShowCard()
        {
            if (_currentCardIndex >= 0 && _currentCardIndex < _currentRoundWords.Count)
            {
                _isCardFlipped = false;
                FlashcardWordText.Text = _currentRoundWords[_currentCardIndex].English;
                FlashcardWordText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF8C00"));
                FlashcardHintText.Text = "кликни, чтобы перевернуть";
                TrainingButtonsPanel.Visibility = Visibility.Collapsed;

                BadCountText.Text = _badCount.ToString();
                GoodCountText.Text = _goodCount.ToString();

                CenterProgressText.Text = $"{_processedInRound} / {_totalInCurrentRound}";

                if (_totalInCurrentRound > 0)
                {
                    double progressPercent = ((double)_processedInRound / _totalInCurrentRound) * 100;
                    TrainingProgressBar.Value = progressPercent;
                }
            }
        }

        private void Flashcard_Click(object sender, MouseButtonEventArgs e)
        {
            if (_currentRoundWords.Count == 0 || _currentCardIndex < 0) return;

            if (!_isCardFlipped)
            {
                FlashcardWordText.Text = _currentRoundWords[_currentCardIndex].Russian;
                FlashcardWordText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#5D4037"));

                FlashcardHintText.Text = "перевод: " + _currentRoundWords[_currentCardIndex].English;

                _isCardFlipped = true;
                TrainingButtonsPanel.Visibility = Visibility.Visible;
            }
            else
            {
                ShowCard();
            }
        }

        private void CardKnown_Click(object sender, RoutedEventArgs e)
        {
            _goodCount++;
            _processedInRound++;
            AdvanceTraining();
        }


        private void CardNext_Click(object sender, RoutedEventArgs e)
        {
            var targetWord = _currentRoundWords[_currentCardIndex];

            if (!_mistakesList.Any(w => w.English.Equals(targetWord.English, StringComparison.OrdinalIgnoreCase)))
            {
                _mistakesList.Add(targetWord);
            }

            _badCount++;
            _processedInRound++;
            AdvanceTraining();
        }

        private void AdvanceTraining()
        {
            _currentCardIndex++;

            if (_currentCardIndex >= _currentRoundWords.Count)
            {
                ShowRoundEndMenu();
            }
            else
            {
                ShowCard();
            }
        }

        private void ShowRoundEndMenu()
        {
            CardTrainingControlsPanel.Visibility = Visibility.Collapsed;
            RoundEndMenuPanel.Visibility = Visibility.Visible;
            ExitTrainingButton.Visibility = Visibility.Collapsed;

            RoundResultSummaryText.Text = $"Слов правильно: {_goodCount}\nОтправлено на повтор: {_mistakesList.Count}";

            if (_mistakesList.Count == 0)
            {
                RepeatMistakesButton.IsEnabled = false;
                RepeatMistakesButton.Content = "Ошибок нет! 🎉";
            }
            else
            {
                RepeatMistakesButton.IsEnabled = true;
                RepeatMistakesButton.Content = $"Повторить еще изучаемое ({_mistakesList.Count}) 🔄";
            }
        }

        private void RepeatMistakes_Click(object sender, RoutedEventArgs e)
        {
            _currentRoundWords = _mistakesList.OrderBy(x => Guid.NewGuid()).ToList();
            _mistakesList.Clear();
            InitNewRound();
        }

        private void RestartAllTraining_Click(object sender, RoutedEventArgs e)
        {
            _currentRoundWords = _allWords.OrderBy(x => Guid.NewGuid()).ToList();
            _mistakesList.Clear();

            _goodCount = 0;
            _badCount = 0;

            InitNewRound();
        }

        private void StopTraining_Click(object sender, RoutedEventArgs e)
        {
            TrainingModeGrid.Visibility = Visibility.Collapsed;
            HeaderPanel.Visibility = Visibility.Visible;
            NormalModeGrid.Visibility = Visibility.Visible;

            LoadDictionary();
        }

        private void DeleteWord_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is WordItem targetWord)
            {
                _allWords.Remove(targetWord);
                SaveDictionary();
            }
        }

        private async void PlayWordAudio_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is WordItem targetWord)
            {
                try
                {
                    string word = targetWord.English.ToLower().Trim();
                    string audioUrl = $"https://dict.youdao.com/dictvoice?audio={Uri.EscapeDataString(word)}&type=2";
                    string tempFile = Path.Combine(Path.GetTempPath(), $"{word}.mp3");

                    if (!File.Exists(tempFile))
                    {
                        byte[] audioBytes = await _httpClient.GetByteArrayAsync(audioUrl);
                        File.WriteAllBytes(tempFile, audioBytes);
                    }

                    _audioPlayer.Close();
                    _audioPlayer.Open(new Uri(tempFile, UriKind.Absolute));
                    _audioPlayer.Play();
                }
                catch { }
            }
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (SearchTextBox.Text == "Поиск слова..." || _allWords == null) return;
            string query = SearchTextBox.Text.ToLower().Trim();

            if (string.IsNullOrEmpty(query))
            {
                WordsListBox.ItemsSource = _allWords;
            }
            else
            {
                var filtered = _allWords.Where(w => w.English.ToLower().Contains(query) || w.Russian.ToLower().Contains(query)).ToList();
                WordsListBox.ItemsSource = filtered;
            }
        }

        private void SearchTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (SearchTextBox.Text == "Поиск слова...")
            {
                SearchTextBox.Text = "";
                SearchTextBox.Foreground = Brushes.Black;
            }
        }

        private void SearchTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SearchTextBox.Text))
            {
                SearchTextBox.Text = "Поиск слова...";
                SearchTextBox.Foreground = Brushes.Gray;
                WordsListBox.ItemsSource = _allWords;
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }
    }
}



