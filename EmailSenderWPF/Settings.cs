using System;
using System.IO;
using System.Text.Json;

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
    public int ParamTimeGet { get; set; } = 600;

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