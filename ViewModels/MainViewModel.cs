using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using PhoneBook.Data;
using PhoneBook.Models;
using PhoneBook.Services;
using System.Windows;

namespace PhoneBook.ViewModels
{
    public class MainViewModel : ObservableObject
    {
        private readonly IDialogService _dialogService;
        private readonly PhoneBookContext _context;

        public ObservableCollection<Contact> Contacts { get; set; }

        private string _name = string.Empty;
        private string _phone = string.Empty;
        private Contact _selectedContact;

        public string Name
        {
            get => _name;
            set => Set(ref _name, value);
        }

        public string Phone
        {
            get => _phone;
            set => Set(ref _phone, value);
        }

        public Contact SelectedContact
        {
            get => _selectedContact;
            set => Set(ref _selectedContact, value);
        }

        public ICommand AddCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand EditCommand { get; }

        public MainViewModel(IDialogService dialogService, PhoneBookContext context)
        {
            _dialogService = dialogService;
            _context = context;

            Contacts = new ObservableCollection<Contact>();
            LoadContacts();

            AddCommand = new RelayCommand(AddContact, CanAddContact);
            DeleteCommand = new RelayCommand<Contact>(DeleteContact, CanDeleteContact);
            EditCommand = new RelayCommand<Contact>(EditContact, CanEditContact);
        }

        private void LoadContacts()
        {
            Contacts.Clear();

            var contactsFromDb = _context.Contacts.OrderBy(c => c.Name).ToList();
            foreach (var contact in contactsFromDb)
            {
                Contacts.Add(contact);
            }
            OnPropertyChanged(nameof(Contacts));
        }

        private void AddContact()
        {
            if (_context.Contacts.Any(c => c.Phone == Phone))
            {
                _dialogService.ShowWarning("Контакт с таким номером телефона уже существует!");
                return;
            }

            try
            {
                var newContact = new Contact(Name, Phone);
                _context.Contacts.Add(newContact);
                _context.SaveChanges();

                // Добавляем в коллекцию (новый контакт уже отслеживается)
                Contacts.Add(newContact);

                Name = string.Empty;
                Phone = string.Empty;
                _dialogService.ShowInfo("Контакт успешно добавлен!");
            }
            catch (ArgumentException ex)
            {
                _dialogService.ShowError(ex.Message, "Ошибка ввода");
            }
        }

        private bool CanAddContact()
        {
            return !string.IsNullOrWhiteSpace(Name) && !string.IsNullOrWhiteSpace(Phone);
        }

        private void DeleteContact(Contact contactToDelete)
        {
            if (contactToDelete == null) return;

            bool confirmed = _dialogService.ShowConfirmation(
                $"Вы действительно хотите удалить контакт \"{contactToDelete.Name}\"?",
                "Подтверждение удаления");

            if (!confirmed) return;

            _context.Contacts.Remove(contactToDelete);
            _context.SaveChanges();

            Contacts.Remove(contactToDelete);

            if (SelectedContact == contactToDelete)
            {
                SelectedContact = null;
            }
        }

        private bool CanDeleteContact(Contact contactToDelete)
        {
            return contactToDelete != null;
        }

        private void EditContact(Contact contactToEdit)
        {
            if (contactToEdit == null) return;

            var trackedContact = _context.Contacts.Find(contactToEdit.Id);
            if (trackedContact == null)
            {
                _dialogService.ShowError("Контакт не найден");
                return;
            }

            EditContactWindow editWindow = null;

            var editViewModel = new ContactEditViewModel(
                _dialogService,
                _context,
                trackedContact,
                onSaveCompleted: () => {
                    LoadContacts();
                    editWindow?.Close();  
                },
                onCancel: () => {
                    editWindow?.Close(); 
                }
            );

            editWindow = new EditContactWindow(editViewModel);
            editWindow.Owner = Application.Current.MainWindow;
            editWindow.ShowDialog();
        }

        private bool CanEditContact(Contact contactToEdit)
        {
            return contactToEdit != null;
        }
    }
}