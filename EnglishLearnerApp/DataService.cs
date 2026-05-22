using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using EnglishLearnerApp.Models;

namespace EnglishLearnerApp
{
    public class DataService
    {
        private readonly string _filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "stories.json");

        public List<Story> LoadStories()
        {
            try
            {
                if (!File.Exists(_filePath)) return new List<Story>();

                string json = File.ReadAllText(_filePath);

                return JsonConvert.DeserializeObject<List<Story>>(json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки: {ex.Message}");
                return new List<Story>();
            }
        }
        public void SaveStories(List<Story> stories)
        {
            try
            {
                string json = JsonConvert.SerializeObject(stories, Formatting.Indented);
                File.WriteAllText("stories.json", json);
            }
            catch (System.Exception ex)
            {
                System.Windows.MessageBox.Show("Ошибка сохранения прогресса: " + ex.Message);
            }
        }
    }
}