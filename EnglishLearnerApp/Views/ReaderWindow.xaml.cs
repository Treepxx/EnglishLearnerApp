using System;
using System.IO;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using EnglishLearnerApp.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EnglishLearnerApp.Views
{
    public partial class ReaderWindow : Page
    {
        private Story _currentStory;
        private string _cleanedWord;
        private MediaPlayer _audioPlayer = new MediaPlayer();
        private static readonly HttpClient _httpClient = new HttpClient();
        private Dictionary<string, string> _translationCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly string _cacheFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "translation_cache.json");

        private readonly Brush _hoverBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF3E0"));
        private readonly Brush _transparentBackground = Brushes.Transparent;

        public ReaderWindow(Story story)
        {
            InitializeComponent();
            _currentStory = story;
            TitleLabel.Text = story.Title;

            LoadTranslationCache();

            try
            {
                string fullText = File.ReadAllText(story.FilePath);
                BuildFormattedText(fullText);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось загрузить файл книги: {ex.Message}");
            }
        }

        private void LoadTranslationCache()
        {
            try
            {
                if (File.Exists(_cacheFilePath))
                {
                    string json = File.ReadAllText(_cacheFilePath);
                    _translationCache = JsonConvert.DeserializeObject<Dictionary<string, string>>(json) ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                }

                EnsureBaseWords();
            }
            catch { }
        }

        private void SaveTranslationCache()
        {
            try
            {
                string json = JsonConvert.SerializeObject(_translationCache, Formatting.Indented);
                File.WriteAllText(_cacheFilePath, json);
            }
            catch { }
        }

        private void EnsureBaseWords()
        {
            var baseWords = new Dictionary<string, string>
            {
                { "two", "два, двое" }, { "young", "молодой, юный" }, { "women", "женщины" },
                { "lived", "жили" }, { "artists", "художники" }, { "real", "настоящий" },
                { "name", "имя" }, { "cold", "холодный, простуда" }, { "fell", "упал, заболел" },
                { "ill", "больной" }, { "pneumonia", "пневмония" }, { "coffee", "кофе" },
                { "morning", "утро" }, { "went", "пошел, отправился" }, { "killed", "убило, погубило" }
            };

            foreach (var pair in baseWords)
            {
                if (!_translationCache.ContainsKey(pair.Key)) _translationCache[pair.Key] = pair.Value;
            }
        }

        private void BuildFormattedText(string fullText)
        {
            ParagraphsStackPanel.Children.Clear();
            string[] paragraphs = fullText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string paragraph in paragraphs)
            {
                string cleanParagraph = paragraph.Trim();
                if (string.IsNullOrWhiteSpace(cleanParagraph)) continue;

                bool isHeader = false;
                double paragraphFontSize = 20;

                if (cleanParagraph.StartsWith("#"))
                {
                    isHeader = true;
                    paragraphFontSize = 28;
                    cleanParagraph = cleanParagraph.TrimStart('#').Trim();
                }

                WrapPanel paragraphPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, isHeader ? 15 : 20) };
                string[] words = cleanParagraph.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                bool isBold = false; bool isItalic = false;

                foreach (string rawWord in words)
                {
                    string cleanWordText = rawWord;
                    bool currentWordBold = isBold || isHeader;
                    bool currentWordItalic = isItalic;

                    if (cleanWordText.StartsWith("**")) { currentWordBold = true; isBold = true; cleanWordText = cleanWordText.Substring(2); }
                    if (cleanWordText.Contains("**")) { int idx = cleanWordText.IndexOf("**"); cleanWordText = cleanWordText.Remove(idx, 2); isBold = false; currentWordBold = true; }
                    if (cleanWordText.StartsWith("*") && !cleanWordText.StartsWith("**")) { currentWordItalic = true; isItalic = true; cleanWordText = cleanWordText.Substring(1); }
                    if (cleanWordText.Contains("*") && !cleanWordText.Contains("**")) { int idx = cleanWordText.IndexOf("*"); cleanWordText = cleanWordText.Remove(idx, 1); isItalic = false; currentWordItalic = true; }

                    if (string.IsNullOrWhiteSpace(cleanWordText)) continue;

                    TextBlock tb = new TextBlock
                    {
                        Text = cleanWordText + " ",
                        FontSize = paragraphFontSize,
                        FontFamily = new FontFamily("Segoe UI"),
                        Cursor = Cursors.Hand,
                        Background = Brushes.Transparent,
                        Margin = new Thickness(0, 2, 0, 2)
                    };

                    if (currentWordBold) tb.FontWeight = FontWeights.Bold;
                    if (currentWordItalic) tb.FontStyle = FontStyles.Italic;

                    tb.MouseEnter += Word_MouseEnter_Highlight;
                    tb.MouseLeave += Word_MouseLeave_Highlight;
                    tb.MouseLeftButtonDown += Word_Click;

                    paragraphPanel.Children.Add(tb);
                }
                ParagraphsStackPanel.Children.Add(paragraphPanel);
            }
        }

        private void Word_MouseEnter_Highlight(object sender, MouseEventArgs e)
        {
            if (sender is TextBlock tb) tb.Background = _hoverBackground;
        }

        private void Word_MouseLeave_Highlight(object sender, MouseEventArgs e)
        {
            if (sender is TextBlock tb) tb.Background = _transparentBackground;
        }

        private async void Word_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is TextBlock tb)
            {
                _cleanedWord = tb.Text.ToLower().Trim(',', '.', '!', '?', ';', ':', '"', '(', ')', '“', '”', ' ', '—', '-');
                if (string.IsNullOrWhiteSpace(_cleanedWord)) return;

                PopupOriginalWord.Text = tb.Text.Trim();

                TranslationPopup.IsOpen = false;
                TranslationPopup.PlacementTarget = tb;
                TranslationPopup.IsOpen = true;

                if (_translationCache.TryGetValue(_cleanedWord, out string cachedTranslation))
                {
                    PopupTranslationText.Text = "перевод: " + cachedTranslation;
                }
                else
                {
                    PopupTranslationText.Text = "перевод: загрузка...";
                    string realTranslation = await GetOnlineTranslationAsync(_cleanedWord);
                    PopupTranslationText.Text = "перевод: " + realTranslation;

                    if (realTranslation != "не удалось загрузить перевод...")
                    {
                        _translationCache[_cleanedWord] = realTranslation;
                        SaveTranslationCache();
                    }
                }
            }
        }

        private async Task<string> GetOnlineTranslationAsync(string word)
        {
            try
            {
                string url = $"https://api.mymemory.translated.net/get?q={Uri.EscapeDataString(word)}&langpair=en|ru";
                string response = await _httpClient.GetStringAsync(url);
                JObject json = JObject.Parse(response);
                string translatedText = json["responseData"]?["translatedText"]?.ToString();

                if (!string.IsNullOrEmpty(translatedText)) return translatedText.ToLower();
            }
            catch { }
            return "не удалось загрузить перевод...";
        }

        private async void PlayAudio_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_cleanedWord)) return;
            try
            {
                string audioUrl = $"https://dict.youdao.com/dictvoice?audio={Uri.EscapeDataString(_cleanedWord)}&type=2";

                string tempFolder = Path.Combine(Path.GetTempPath(), "EnglishLearnerAppAudio");
                if (!Directory.Exists(tempFolder)) Directory.CreateDirectory(tempFolder);

                string tempFile = Path.Combine(tempFolder, $"{_cleanedWord}.mp3");

                if (!File.Exists(tempFile))
                {
                    byte[] audioBytes = await _httpClient.GetByteArrayAsync(audioUrl);

                    File.WriteAllBytes(tempFile, audioBytes);
                }

                _audioPlayer.Close();
                _audioPlayer.Open(new Uri(tempFile, UriKind.Absolute));
                _audioPlayer.Play();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка звука: {ex.Message}");
            }
        }

        private void ClosePopup_Click(object sender, RoutedEventArgs e)
        {
            TranslationPopup.IsOpen = false;
        }

        private void AddToDictionary_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_cleanedWord)) return;
            try
            {
                string dictPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dictionary.json");
                List<WordItem> userDictionary = new List<WordItem>();

                if (File.Exists(dictPath))
                {
                    string json = File.ReadAllText(dictPath);
                    userDictionary = JsonConvert.DeserializeObject<List<WordItem>>(json) ?? new List<WordItem>();
                }

                bool alreadyExists = userDictionary.Exists(w => w.English.Equals(_cleanedWord, StringComparison.OrdinalIgnoreCase));

                if (!alreadyExists)
                {
                    string cleanRussianTranslation = PopupTranslationText.Text.Replace("перевод: ", "").Trim();

                    userDictionary.Add(new WordItem
                    {
                        English = _cleanedWord,
                        Russian = cleanRussianTranslation
                    });

                    string updatedJson = JsonConvert.SerializeObject(userDictionary, Formatting.Indented);
                    File.WriteAllText(dictPath, updatedJson);

                    ShowSnackbar($"Слово '{_cleanedWord}' добавлено в изучаю!");
                    TranslationPopup.IsOpen = false;
                }
                else
                {
                    ShowSnackbar($"Слово '{_cleanedWord}' уже есть в словаре.");
                    TranslationPopup.IsOpen = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось сохранить слово: {ex.Message}");
            }
        }

        private async void ShowSnackbar(string message)
        {
            NotificationText.Text = message;
            NotificationSnackbar.Visibility = Visibility.Visible;
            for (double i = 0; i <= 1; i += 0.1)
            {
                NotificationSnackbar.Opacity = i;
                await Task.Delay(15);
            }
            await Task.Delay(2000);
            for (double i = 1; i >= 0; i -= 0.1)
            {
                NotificationSnackbar.Opacity = i;
                await Task.Delay(15);
            }
            NotificationSnackbar.Visibility = Visibility.Collapsed;
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            SaveProgress();
            NavigationService.GoBack();
        }

        private void SaveProgress()
        {
            DataService ds = new DataService();
            List<Story> stories = ds.LoadStories();
            var storyToUpdate = stories.Find(s => s.Title == _currentStory.Title);
            if (storyToUpdate != null)
            {
                storyToUpdate.Progress = _currentStory.Progress;
                ds.SaveStories(stories);
            }
        }

        private void TextScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (TextScrollViewer.ScrollableHeight > 0)
            {
                double percentage = (TextScrollViewer.VerticalOffset / TextScrollViewer.ScrollableHeight) * 100;
                int currentProgress = (int)Math.Round(percentage);
                if (currentProgress > _currentStory.Progress)
                {
                    _currentStory.Progress = currentProgress;
                }
            }
            else
            {
                _currentStory.Progress = 100;
            }
        }
    }
}