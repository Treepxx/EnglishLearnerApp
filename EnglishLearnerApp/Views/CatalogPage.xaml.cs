using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using EnglishLearnerApp.Models;
using EnglishLearnerApp.Views;

namespace EnglishLearnerApp
{
    public partial class CatalogPage : Page
    {
        public CatalogPage()
        {
            InitializeComponent();

            this.Loaded += CatalogPage_Loaded;
        }

        private void CatalogPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void LoadData()
        {
            DataService ds = new DataService();
            List<Story> stories = ds.LoadStories();
            StoriesListBox.ItemsSource = stories;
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
            if (sender is System.Windows.Controls.Primitives.ToggleButton tb && tb.DataContext is Story story)
            {
                DataService ds = new DataService();
                List<Story> stories = ds.LoadStories();

                var storyToUpdate = stories.Find(s => s.Title == story.Title);
                if (storyToUpdate != null)
                {
                    storyToUpdate.IsFavorite = story.IsFavorite;
                    ds.SaveStories(stories);
                }
            }
        }
    }
}