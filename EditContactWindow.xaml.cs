using System.Windows;
using PhoneBook.ViewModels;

namespace PhoneBook
{
    public partial class EditContactWindow : Window
    {
        // Конструктор без параметров для XAML
        public EditContactWindow()
        {
            InitializeComponent();
        }

        // Конструктор с ViewModel
        public EditContactWindow(ContactEditViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}