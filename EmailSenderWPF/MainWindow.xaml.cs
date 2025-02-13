using System;
using System.IO;
using System.Windows;
using Ookii.Dialogs.Wpf; // Для выбора папок
using MailKit.Net.Imap;
using MailKit.Search;
using MimeKit;
using System.Text.Json;
using MailKit;
using System.Net.Mail;
using System.Diagnostics;
using System.Net;
using System.Windows.Threading;
using System.Runtime;

namespace EmailSenderWPF
{
    public partial class MainWindow : Window
    {
        //private FileSystemWatcher watcher;
        //List<FileSystemWatcher> watchers = new List<FileSystemWatcher>();
        private bool isMonitoring = false;
        private readonly string settingsFilePath = "settings.json"; // Путь к файлу настроек
        private Settings? settings;
        private DispatcherTimer timer;
        private DispatcherTimer timerGet;
        private DateTime timeFromGet = DateTime.UtcNow;
        private bool isTimerGetRunning = false;

        public MainWindow()
        {
            InitializeComponent();

            timer = new DispatcherTimer();
            timerGet = new DispatcherTimer();
            

            // Загрузка настроек при старте
            LoadSettings();

            if (settings != null)
            {
                timer.Interval = TimeSpan.FromSeconds(settings.ParamTimeSpan);
                timerGet.Interval = TimeSpan.FromSeconds(settings.ParamTimeGet);
            }
            else
            {
                timer.Interval = TimeSpan.FromSeconds(10);
                timerGet.Interval = TimeSpan.FromSeconds(600);
            }

            timer.Tick += Watcher_Created;
            timerGet.Tick += DoGetMailsPerTick;

        }

        private void DoGetMailsPerTick(object? sender, EventArgs e)
        {
            GetMails();
        }

        private void LoadSettings()
        {
            settings = Settings.Load(settingsFilePath);

            // Применение настроек к интерфейсу
            txtFolderPath.Text = settings.FolderPath;
            txtSmtpServer.Text = settings.SmtpServer;
            txtSmtpPort.Text = settings.SmtpPort.ToString();
            txtSmtpLogin.Text = settings.SmtpLogin;
            txtSmtpPassword.Password = settings.SmtpPassword;
            chkStartMonitoringOnStartup.IsChecked = settings.StartMonitoringOnStartup;
            txtSaveFolderPath.Text = settings.SaveFolderPath; // Новая настройка для папки сохранения писем
            txtImapServer.Text = settings.ImapServer;
            txtImapPort.Text = settings.ImapPort.ToString();
            txtImapLogin.Text = settings.ImapLogin;
            txtImapPassword.Password = settings.ImapPassword;
            SenderEmail.Text = settings.SenderEmail;
            txtLetter.Text = settings.TxtLetter;
            ParamTimeSpan.Text = settings.ParamTimeSpan.ToString();
            ParamTimeGet.Text = settings.ParamTimeGet.ToString();
            StartGetMailsOnStartup.IsChecked = settings.StartGetMailsOnStartup;

            // Автоматический запуск мониторинга при старте (если выбрано)
            if (settings.StartMonitoringOnStartup)
            {
                btnStartMonitoring_Click(null, null);
            }

            if (settings.StartGetMailsOnStartup)
            {
                StartGetMailTimer();
            }
        }

        private void StartGetMailTimer()
        {
            if (!isTimerGetRunning)
            {
                timerGet.Start();
                Log($"Мониторинг входящей почты запущен");
                isTimerGetRunning = true;
            }
            else
            {
                Log($"Мониторинг входящей почты уже запущен");
            }
        }

        private void StopGetMailTimer()
        {
            if (isTimerGetRunning)
            {
                timerGet.Stop();
                Log($"Мониторинг входящей почты остановлен");
                isTimerGetRunning = false;
            }
            else
            {
                Log($"Мониторинг входящей почты еще не запускался");
            }

        }

        private void SaveSettings()
        {
            // Сохранение текущих настроек
            settings.FolderPath = txtFolderPath.Text.Trim();
            settings.SmtpServer = txtSmtpServer.Text.Trim();
            if (int.TryParse(txtSmtpPort.Text, out int smtpPort))
            {
                settings.SmtpPort = smtpPort;
            }
            settings.SmtpLogin = txtSmtpLogin.Text.Trim();
            settings.SmtpPassword = txtSmtpPassword.Password.Trim();
            settings.StartMonitoringOnStartup = chkStartMonitoringOnStartup.IsChecked ?? false;
            settings.StartGetMailsOnStartup = StartGetMailsOnStartup.IsChecked ?? false;
            settings.SaveFolderPath = txtSaveFolderPath.Text.Trim(); // Сохраняем путь для папки сохранения писем
            settings.ImapServer = txtImapServer.Text.Trim();
            if (int.TryParse(txtImapPort.Text, out int imapPort))
            {
                settings.ImapPort = imapPort;
            }
            if (int.TryParse(ParamTimeGet.Text, out int TimeGet))
            {
                settings.ParamTimeGet = TimeGet;
            }
            settings.ImapLogin = txtImapLogin.Text.Trim();
            settings.ImapPassword = txtImapPassword.Password.Trim();
            settings.SenderEmail = SenderEmail.Text.Trim();
            settings.TxtLetter = txtLetter.Text.Trim();
            if (int.TryParse(ParamTimeSpan.Text, out int paramTimeSpan))
            {
                settings.ParamTimeSpan = paramTimeSpan;
            }



            settings.Save(settingsFilePath);

            if (timer != null)
                timer.Interval = TimeSpan.FromSeconds(settings.ParamTimeSpan);

            Log("Настройки успешно сохранены.");
        }

        private void btnBrowse_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new VistaFolderBrowserDialog
            {
                Description = "Выберите папку для мониторинга",
                UseDescriptionForTitle = true,
                ShowNewFolderButton = true
            };

            if (dialog.ShowDialog() == true)
            {
                txtFolderPath.Text = dialog.SelectedPath;
            }
        }

        private void btnSaveFolderBrowse_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new VistaFolderBrowserDialog
            {
                Description = "Выберите папку для сохранения писем",
                UseDescriptionForTitle = true,
                ShowNewFolderButton = true
            };

            if (dialog.ShowDialog() == true)
            {
                txtSaveFolderPath.Text = dialog.SelectedPath;
            }
        }

        private void btnSaveSettings_Click(object sender, RoutedEventArgs e)
        {
            SaveSettings(); // Вызываем метод для сохранения настроек
        }

        private void btnStartMonitoring_Click(object sender, RoutedEventArgs e)
        {
            if (!isMonitoring)
            {


                //watchers = GetFoldersContainingAtSymbol(folderPath);
                //watcher = new FileSystemWatcher
                //{
                //    Path = folderPath,
                //    NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName,
                //    Filter = "*.*"
                //};
                //foreach(var watcher in watchers)
                //{
                //watcher.Created += Watcher_Created;
                //watcher.EnableRaisingEvents = true;
                //}
                timer.Start();

                isMonitoring = true;
                Log("Мониторинг папок запущен.");
            }
            else
            {
                MessageBox.Show("Мониторинг уже запущен.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }

            StartGetMailTimer();
        }

        private List<string> GetFoldersContainingAtSymbol(string directoryPath)
        {
            List<string> result = new List<string>();

            if (Directory.Exists(directoryPath))
            {
                // Получаем все папки в указанной директории
                string[] subDirectories = Directory.GetDirectories(directoryPath, "*", SearchOption.AllDirectories);

                foreach (string dir in subDirectories)
                {
                    string[] files = Directory.GetFiles(dir);
                    // Проверяем, содержит ли имя папки символ "@"
                    if (Path.GetFileName(dir).Contains("@") && files.Length >0)
                    {
                        result.Add(dir);
                    }
                }
            }
            else
            {
                throw new DirectoryNotFoundException($"Указанный путь не существует: {directoryPath}");
            }

            return result;
        }

        //private async void Watcher_Created(object sender, FileSystemEventArgs e)
        private void Watcher_Created(object? sender, EventArgs e)
        {
            string folderPath = txtFolderPath.Text.Trim();
            if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
            {
                MessageBox.Show("Укажите существующую папку для мониторинга.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            List<string> folders = GetFoldersContainingAtSymbol(folderPath);

            try
            {
                foreach (string folder in folders)
                {
                    string[] filesName = Directory.GetFiles(folder);
                    // Получаем значения из UI элементов в главном потоке
                    var smtpServer = txtSmtpServer.Text.Trim();
                    var smtpPort = int.Parse(txtSmtpPort.Text.Trim());
                    var smtpLogin = txtSmtpLogin.Text.Trim();
                    var smtpPassword = txtSmtpPassword.Password.Trim();
                    var letter = txtLetter.Text;

                    string recipientEmail = Path.GetFileName(folder);
                    string subject = $"Файл: " + filesName != null ? Path.GetFileName(filesName[0]) : " ";
                    string body = letter;

                    Log($"Новый файл обнаружен: {folder}");

                    SendEmailAsync(
                        smtpServer,
                        smtpPort,
                        smtpLogin,
                        smtpPassword,
                        recipientEmail,
                        subject,
                        body,
                        folder
                    );
                }
            }
            catch (Exception ex)
            {
                Log($"Ошибка при обработке файла: {ex.Message}");
            }
        }

        //private async Task<bool> WaitForFileAccess(string filePath, int timeout)
        //{
        //    var cancelTime = DateTime.Now.AddMilliseconds(timeout);

        //    while (DateTime.Now < cancelTime)
        //    {
        //        try
        //        {
        //            using (FileStream stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.None))
        //            {
        //                return true;
        //            }
        //        }
        //        catch (IOException)
        //        {
        //            await Task.Delay(100);
        //        }
        //    }
        //    return false;
        //}

        //private async Task<bool> AreFilesReadyAsync(string folderPath)
        //{
        //    try
        //    {
        //        var files = Directory.GetFiles(folderPath);
        //        foreach (var file in files)
        //        {
        //            if (!await WaitForFileAccess(file, 500))
        //            {
        //                return false;
        //            }
        //        }
        //        return true;
        //    }
        //    catch (Exception ex)
        //    {
        //        await LogAsync($"Ошибка при проверке готовности файлов: {ex.Message}");
        //        return false;
        //    }
        //}

        private async Task LogAsync(string message)
        {
            // Логирование через Dispatcher, чтобы обновлять UI из любого потока
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                Debug.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}");
                // Если у вас есть TextBox для логов, можно обновить его здесь
                // txtLog.AppendText($"{message}\n");
            });
        }

        private void SendEmailAsync(string smtpServer, int smtpPort, string senderEmail,
                                    string senderPassword, string recipientEmail, 
                                    string subject, string body, string folderPath)
        {
            var attachmentsPaths = new List<string>();
            var attachments = new List<Attachment>();
   

            try
            {
                // Сначала создаем все вложения отдельно от письма
                if (Directory.Exists(folderPath))
                {
                    foreach (string filePath in Directory.GetFiles(folderPath))
                    {
                        try
                        {
                            if (filePath.Contains("~$"))
                                continue;

                            if (!CheckFileForSent(filePath))
                                return;

                            var attachment = new Attachment(filePath);
                            attachments.Add(attachment);
                            attachmentsPaths.Add(filePath);
                            Log($"Подготовлено вложение: {Path.GetFileName(filePath)}");
                        }
                        catch (Exception ex)
                        {
                            Log($"Ошибка при подготовке вложения {Path.GetFileName(filePath)}: {ex.Message}");
                        }
                    }
                }

                // Теперь отправляем письмо в отдельном блоке
                using (var mail = new MailMessage())
                {
                    var setEmail = SenderEmail.Text.Trim();
                    mail.From = new MailAddress(setEmail);
                    mail.To.Add(recipientEmail);
                    mail.Subject = subject;
                    mail.Body = body;

                    // Добавляем подготовленные вложения
                    foreach (var attachment in attachments)
                    {
                        mail.Attachments.Add(attachment);
                    }

                    using (var smtpClient = new SmtpClient(smtpServer, smtpPort))
                    {
                        smtpClient.Credentials = new NetworkCredential(senderEmail, senderPassword);
                        smtpClient.EnableSsl = true;

                        try
                        {
                            smtpClient.Send(mail);
                            Log($"Письмо успешно отправлено на {recipientEmail} с {mail.Attachments.Count} вложениями.");
                        }
                        catch (Exception ex)
                        {
                            Log($"Ошибка при отправке письма: {ex.Message}");
                            throw; // Пробрасываем исключение дальше для корректной обработки в finally
                        }
                    }
                }

                // Освобождаем все вложения
                foreach (var attachment in attachments)
                {
                    attachment.Dispose();
                }
                attachments.Clear();

                // Принудительно вызываем сборку мусора
                //GC.Collect();
                //GC.WaitForPendingFinalizers();
                
                // Теперь пытаемся удалить файлы
                foreach (string filePath in attachmentsPaths)
                {
                    for (int attempt = 0; attempt < 3; attempt++) // Делаем три попытки удаления
                    {
                        try
                        {
                            if (File.Exists(filePath))
                            {
                                File.Delete(filePath);
                                Log($"Файл удален: {Path.GetFileName(filePath)}");
                                break; // Если удаление успешно, прерываем цикл попыток
                            }
                        }
                        catch (IOException) when (attempt < 2)
                        {
                            Task.Delay(500); // Ждем 500мс между попытками
                            continue;
                        }
                        catch (Exception ex)
                        {
                            Log($"Ошибка при удалении файла {Path.GetFileName(filePath)}: {ex.Message}");
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log($"Общая ошибка при отправке: {ex.Message}");

                // В случае ошибки тоже освобождаем ресурсы
                foreach (var attachment in attachments)
                {
                    try
                    {
                        attachment.Dispose();
                    }
                    catch { } // Игнорируем ошибки при очистке
                }
                throw;
            }
        }

        private bool CheckFileForSent(string filePath)
        {
            bool isAvailableFile = false;

            if (File.Exists(filePath))
            {
                try
                {
                    // Попытка открыть файл в режиме только для чтения
                    using (FileStream stream = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    {
                        Console.WriteLine("Файл не занят и может быть удален.");
                        isAvailableFile = true;
                        stream.Close();
                    }
                    Log("Файл доступен: " + Path.GetFileName(filePath));
                }
                catch (IOException ex)
                {
                    Log($"Файл занят другим процессом: {ex.Message}");
                }
                catch (UnauthorizedAccessException ex)
                {
                    Log($"Недостаточно прав для доступа к файлу: {ex.Message}");
                }
                catch (Exception ex)
                {
                    Log($"Произошла ошибка: {ex.Message}");
                }
            }
            else
            {
                Log("Файл не существует.");
            }

            return isAvailableFile;
        }

        private bool AreFilesReady(string folderPath)
        {
            try
            {
                foreach (string filePath in Directory.GetFiles(folderPath))
                {
                    using (FileStream stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.None))
                    {
                        // Если успешно открыли, файл готов
                    }
                }
                return true; // Все файлы готовы
            }
            catch (IOException)
            {
                return false; // Файлы еще не готовы
            }
        }

        private void btnStopMonitoring_Click(object sender, RoutedEventArgs e)
        {
            if (isMonitoring)
            {
                timer.Stop();
                isMonitoring = false;
                Log("Мониторинг папки остановлен.");
            }

            StopGetMailTimer();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            SaveSettings(); // Сохраняем настройки при закрытии программы
        }
        
        private async Task FetchEmailsAsync(string imapServer, int imapPort, string login, string password, DateTime timeFrom)
        {
            try
            {
                using (var client = new ImapClient())
                {
                    await client.ConnectAsync(imapServer, imapPort, true);
                    await client.AuthenticateAsync(login, password);

                    var inbox = client.Inbox;
                    await inbox.OpenAsync(FolderAccess.ReadOnly);

                    Log($"Подключено к IMAP-серверу. Всего писем: {inbox.Count}");

                    // Фильтр: письма, полученные за последние N минут
                    //var now = DateTime.UtcNow;
                    //var timeFrom = now.AddMinutes(-timeOffsetMinutes - 5);  // 10 мин назад
                    //var timeTo = now.AddMinutes(-timeOffsetMinutes);        // 5 мин назад

                    //var query = SearchQuery.DeliveredAfter(timeFrom).And(SearchQuery.DeliveredBefore(timeTo));
                    var query = SearchQuery.SentSince(timeFrom);
                    var uids = await inbox.SearchAsync(query);

                    if (uids.Count == 0)
                    {
                        Log("Нет новых писем за указанный период.");
                    }

                    foreach (var uid in uids)
                    {
                        var message = await inbox.GetMessageAsync(uid);

                        string sender = message.From.Mailboxes.FirstOrDefault()?.Address ?? "Неизвестный отправитель";
                        string subject = message.Subject;
                        string body = message.TextBody;
                        string htmlBody = message.HtmlBody;

                        DateTime receivedDate = message.Date.UtcDateTime;

                        if (receivedDate >= timeFrom)
                        {

                            Log($"Получено письмо от {sender}, тема: {subject}, время: {receivedDate}");

                            // Сохраняем письмо
                            string saveFolderPath = txtSaveFolderPath.Text.Trim();
                            if (string.IsNullOrEmpty(saveFolderPath) || !Directory.Exists(saveFolderPath))
                            {
                                Log("Путь для сохранения писем не указан или недоступен.");
                                continue;
                            }

                            string folderPath = Path.Combine(saveFolderPath, sender.Replace(@"\", "_").Replace(@"/", "_").Replace(@"<", "_").Replace(@">", "_").Replace("\"", "_"));

                            if (!Directory.Exists(folderPath))
                                Directory.CreateDirectory(folderPath);

                            File.WriteAllText(Path.Combine(folderPath, $"{DateTime.Now.ToString("yyyy-MM-dd_HHmm")}_Тема.txt"), subject);
                            
                            if (body != null && body != "")
                                File.WriteAllText(Path.Combine(folderPath, $"{DateTime.Now.ToString("yyyy-MM-dd_HHmm")}_Текст.txt"), body);

                            if (htmlBody != null && htmlBody != "")
                                File.WriteAllText(Path.Combine(folderPath, $"{DateTime.Now.ToString("yyyy-MM-dd_HHmm")}_Текст.html"), htmlBody);

                            // Сохраняем вложения
                            foreach (var attachment in message.Attachments)
                            {
                                if (attachment is MimePart mimePart)
                                {
                                    string fileName = mimePart.FileName;
                                    string filePath = Path.Combine(folderPath, fileName);
                                    using (var stream = File.Create(filePath))
                                    {
                                        await mimePart.Content.DecodeToAsync(stream);
                                    }
                                    Log($"Сохранено вложение: {fileName}");
                                }
                            }
                        }
                    }

                    await client.DisconnectAsync(true);
                    Log("Получение писем завершено.");

                    timeFromGet = DateTime.UtcNow.AddMinutes(-1);
                }
            }
            catch (Exception ex)
            {
                Log($"Ошибка при получении писем: {ex.Message}");
            }
        }

        private void GetMails()
        {
            string imapServer = txtImapServer.Text.Trim();
            int imapPort;
            if (string.IsNullOrEmpty(imapServer) || !int.TryParse(txtImapPort.Text, out imapPort))
            {
                MessageBox.Show("Укажите корректный IMAP-сервер и порт.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            string login = txtImapLogin.Text.Trim();
            string password = txtImapPassword.Password.Trim();

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Укажите логин и пароль для IMAP.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            FetchEmailsAsync(imapServer, imapPort, login, password, timeFromGet);
        }
        private void btnFetchEmails_Click(object sender, RoutedEventArgs e)
        {
            GetMails();
            //string imapServer = txtImapServer.Text.Trim();
            //int imapPort;
            //if (string.IsNullOrEmpty(imapServer) || !int.TryParse(txtImapPort.Text, out imapPort))
            //{
            //    MessageBox.Show("Укажите корректный IMAP-сервер и порт.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            //    return;
            //}

            //string login = txtImapLogin.Text.Trim();
            //string password = txtImapPassword.Password.Trim();

            //if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            //{
            //    MessageBox.Show("Укажите логин и пароль для IMAP.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            //    return;
            //}

            //FetchEmailsAsync(imapServer, imapPort, login, password, timeFromGet);
        }

        private void Log(string message)
        {
            Dispatcher.Invoke(() =>
            {
                lstLog.Items.Add(DateTime.Now.ToString("HH:mm:ss") + " - " + message);
                lstLog.ScrollIntoView(lstLog.Items[lstLog.Items.Count - 1]);
            });
        }
    }

    // Класс для хранения настроек
    public class Settings
    {
        public string FolderPath { get; set; } = string.Empty;
        public string SmtpServer { get; set; } = string.Empty;
        public int SmtpPort { get; set; } = 587;
        public string SmtpLogin { get; set; } = string.Empty;
        public string SmtpPassword { get; set; } = string.Empty;
        public bool StartMonitoringOnStartup { get; set; } = false;
        public bool StartGetMailsOnStartup { get; set; } = false;
        public string SaveFolderPath { get; set; } = string.Empty; // Новый параметр для папки сохранения писем
        public string ImapServer { get; set; } = string.Empty;
        public int ImapPort { get; set; } = 993;
        public string ImapLogin { get; set; } = string.Empty;
        public string ImapPassword { get; set; } = string.Empty;
        public string SenderEmail { get; set; } = string.Empty;
        public string TxtLetter { get; set; } = string.Empty;
        public int ParamTimeSpan { get; set; } = 10;
        public int ParamTimeGet { get; set; } = 120;

        // Метод для сохранения настроек в файл
        public void Save(string filePath)
        {
            try
            {
                string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(filePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при сохранении настроек: {ex.Message}");
            }
        }

        // Метод для загрузки настроек из файла
        public static Settings Load(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    string json = File.ReadAllText(filePath);
                    return JsonSerializer.Deserialize<Settings>(json);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при загрузке настроек: {ex.Message}");
            }
            return new Settings(); // Возвращаем пустые настройки, если файл не найден
        }
    }
}