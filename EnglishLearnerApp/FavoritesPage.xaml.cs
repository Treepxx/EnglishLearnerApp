using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using EnglishLearnerApp.Models;
using EnglishLearnerApp.Views;

namespace EnglishLearnerApp
{
    public partial class FavoritesPage : Page
    {
        public FavoritesPage()
        {
            InitializeComponent();
            this.Loaded += FavoritesPage_Loaded;
        }

        private void FavoritesPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void LoadData()
        {
            DataService ds = new DataService();
            List<Story> allStories = ds.LoadStories();
            List<Story> favoriteStories = allStories.FindAll(s => s.IsFavorite);

            StoriesListBox.ItemsSource = favoriteStories;
        }

        private void StoriesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (StoriesListBox.SelectedItem is Story selectedStory)
            {
                NavigationService.Navigate(new ReaderWindow(selectedStory));
                StoriesListBox.SelectedItem = null;
            }
        }

        private void Bookmark_Click(object sender, RoutedEventArgs e)
        {
            if (sender is ToggleButton tb && tb.DataContext is Story story)
            {
                DataService ds = new DataService();
                List<Story> stories = ds.LoadStories();
                var storyToUpdate = stories.Find(s => s.Title == story.Title);
                if (storyToUpdate != null)
                {
                    storyToUpdate.IsFavorite = story.IsFavorite;
                    ds.SaveStories(stories);
                }

                LoadData();
            }
        }
    }
}