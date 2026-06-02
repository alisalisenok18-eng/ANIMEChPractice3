using System.Windows;
using ANIMECh.ViewModels;

namespace ANIMECh
{
    public partial class MainWindow : Window
    {
        private MainViewModel viewModel;
        public MainWindow()
        {
            InitializeComponent();
            viewModel = new MainViewModel();
            DataContext = viewModel;
        }
    }
}