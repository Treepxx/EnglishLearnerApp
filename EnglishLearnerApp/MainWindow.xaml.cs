using System.Windows;
using EnglishLearnerApp.Views; 

namespace EnglishLearnerApp
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            MainFrame.Navigate(new CatalogPage());
        }

        private void ToCatalog_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new CatalogPage());
        }

        private void ToFavorites_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new FavoritesPage());
        }

        private void ToDictionary_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new DictionaryPage());
        }
    }
}