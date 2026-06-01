using System;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using PhoneBook.Data;
using PhoneBook.Models;
using PhoneBook.Services;

namespace PhoneBook.ViewModels
{
    public class ContactEditViewModel : ObservableObject
    {
        private readonly IDialogService _dialogService;
        private readonly PhoneBookContext _context;
        private readonly Action _onSaveCompleted;
        private readonly Action _onCancel;  

        private Contact _contact;
        private string _name;
        private string _phone;
        private bool _isNewContact;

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

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }

   
        public ContactEditViewModel(IDialogService dialogService, PhoneBookContext context, Contact contactToEdit, Action onSaveCompleted, Action onCancel)
        {
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _onSaveCompleted = onSaveCompleted ?? throw new ArgumentNullException(nameof(onSaveCompleted));
            _onCancel = onCancel ?? throw new ArgumentNullException(nameof(onCancel)); 

            if (contactToEdit == null)
            {
                _isNewContact = true;
                _contact = new Contact();
                Name = string.Empty;
                Phone = string.Empty;
            }
            else
            {
                _isNewContact = false;

                var entry = _context.Entry(contactToEdit);
                if (entry.State == EntityState.Detached)
                {
                    _contact = _context.Contacts.Find(contactToEdit.Id);
                    if (_contact == null)
                    {
                        throw new InvalidOperationException("Контакт не найден в базе данных");
                    }
                }
                else
                {
                    _contact = contactToEdit;
                }

                Name = _contact.Name;
                Phone = _contact.Phone;
            }

            SaveCommand = new RelayCommand(SaveContact, CanSaveContact);
            CancelCommand = new RelayCommand(Cancel); 
        }

        private bool CanSaveContact()
        {
            return !string.IsNullOrWhiteSpace(Name) && !string.IsNullOrWhiteSpace(Phone);
        }

        private void SaveContact()
        {
            try
            {
                // Валидация имени
                if (string.IsNullOrWhiteSpace(Name))
                {
                    _dialogService.ShowError("Имя не может быть пустым.", "Ошибка ввода");
                    return;
                }

                // Валидация телефона
                if (!IsValidPhoneFormat(Phone))
                {
                    _dialogService.ShowError("Номер телефона должен быть в формате:\n" +
                                            "• +7XXXXXXXXXX (10 цифр после +7)\n" +
                                            "• XXXXXXXXXX (10 цифр)\n" +
                                            "• +7 (999) 765-43-21",
                                            "Ошибка формата");
                    return;
                }

                System.Diagnostics.Debug.WriteLine($"SaveContact: _isNewContact={_isNewContact}, Name={Name}, Phone={Phone}");

                if (_isNewContact)
                {
                    // Для нового контакта используем конструктор, который выбросит исключение при неверном формате
                    var newContact = new Contact(Name, Phone);
                    _context.Contacts.Add(newContact);
                }
                else
                {
                    _contact.Name = Name;

                    if (_contact.Phone != Phone)
                    {
                        if (!IsValidPhoneFormat(Phone))
                        {
                            throw new ArgumentException("Некорректный формат номера телефона");
                        }
                        _contact.Phone = Phone;
                    }
                }

                _context.SaveChanges();
                _dialogService.ShowInfo(_isNewContact ? "Контакт успешно добавлен!" : "Контакт успешно обновлён!");
                _onSaveCompleted?.Invoke();
            }
            catch (ArgumentException ex)
            {
                _dialogService.ShowError(ex.Message, "Ошибка ввода");
            }
            catch (DbUpdateException ex)
            {
                _dialogService.ShowError($"Ошибка при сохранении в базу данных: {ex.InnerException?.Message ?? ex.Message}", "Ошибка БД");
            }
            catch (Exception ex)
            {
                _dialogService.ShowError($"Произошла ошибка: {ex.Message}", "Ошибка");
            }
        }

        private bool IsValidPhoneFormat(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return false;
            return System.Text.RegularExpressions.Regex.IsMatch(phone, @"^\+7\d{10}$") ||
                   System.Text.RegularExpressions.Regex.IsMatch(phone, @"^\d{10}$") ||
                   System.Text.RegularExpressions.Regex.IsMatch(phone, @"^\+7 \(\d{3}\) \d{3}-\d{2}-\d{2}$");
        }

        private void Cancel()
        {
            _onCancel?.Invoke(); 
        }
    }
}