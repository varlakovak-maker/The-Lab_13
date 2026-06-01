using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PhoneBook.Data;
using PhoneBook.Models;
using PhoneBook.Services;
using PhoneBook.ViewModels;
using System.Windows;

namespace PhoneBook
{
    public partial class App : Application
    {
        private ServiceProvider _serviceProvider;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var services = new ServiceCollection();

            var connectionString = "Server=localhost\\SQLEXPRESS;Database=PhoneBookDB_Varlakov_2307e1;Trusted_Connection=True;TrustServerCertificate=True;";

            services.AddDbContext<PhoneBookContext>(options =>
                options.UseSqlServer(connectionString));

            services.AddSingleton<IDialogService, DialogService>();
            services.AddTransient<MainViewModel>();

            // ДОБАВЬТЕ РЕГИСТРАЦИЮ EditContactWindow
            services.AddTransient<EditContactWindow>();

            services.AddSingleton<MainWindow>(sp =>
            {
                var window = new MainWindow();
                window.DataContext = sp.GetRequiredService<MainViewModel>();
                return window;
            });

            var serviceProvider = services.BuildServiceProvider();
            _serviceProvider = serviceProvider;

            try
            {
                using (var scope = serviceProvider.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<PhoneBookContext>();
                    context.Database.EnsureCreated();
                    var count = context.Contacts.Count();
                    System.Diagnostics.Debug.WriteLine($"В базе данных {count} контактов");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения к БД: {ex.Message}", "Ошибка");
            }

            var mainWindow = serviceProvider.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _serviceProvider?.Dispose();
            base.OnExit(e);
        }
    }
}