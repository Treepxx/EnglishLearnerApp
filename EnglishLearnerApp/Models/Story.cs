using System;
using System.IO;
using Newtonsoft.Json;

namespace EnglishLearnerApp.Models
{
    public class Story
    {
        public string Title { get; set; }
        public string Level { get; set; }
        public int Progress { get; set; }
        public bool IsFavorite { get; set; }
        public string FilePath { get; set; }
        public string ImagePath { get; set; }

 
        [JsonIgnore]
        public Uri FullImagePath
        {
            get
            {
                try
                {
                    if (string.IsNullOrEmpty(ImagePath)) return null;

                    string cleanPath = ImagePath
                        .Replace("\f", "/f")
                        .Replace("\n", "/n")
                        .Replace("\r", "/r")
                        .Replace("\t", "/t")
                        .Replace("\b", "/b")
                        .Replace("\\", "/");

                    string absolutePath = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, cleanPath));

                    if (!File.Exists(absolutePath))
                    {
                        System.Diagnostics.Debug.WriteLine($"[ОШИБКА] Картинка не найдена по пути: {absolutePath}");
                        return null;
                    }

                    return new Uri(absolutePath, UriKind.Absolute);
                }
                catch
                {
                    return null;
                }
            }
        }
    }
}