using System;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Dreamward.Models;

namespace Dreamward.Services;

public static class SaveBackupService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic)
    };

    public static bool TryExportSlotToFile(SaveSlot slot, string filePath, out string message)
    {
        try
        {
            string? dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonSerializer.Serialize(slot, JsonOptions);
            File.WriteAllText(filePath, json);
            message = $"Сохранение (Слот #{slot.SlotId}) экспортировано в {Path.GetFileName(filePath)}.";
            return true;
        }
        catch (Exception ex)
        {
            message = $"Ошибка экспорта JSON: {ex.Message}";
            return false;
        }
    }

    public static bool TryImportSlotFromFile(string filePath, out SaveSlot? importedSlot, out string message)
    {
        importedSlot = null;
        try
        {
            if (!File.Exists(filePath))
            {
                message = "Файл резервной копии не найден.";
                return false;
            }

            string json = File.ReadAllText(filePath);
            var slot = JsonSerializer.Deserialize<SaveSlot>(json, JsonOptions);

            if (slot is null || string.IsNullOrWhiteSpace(slot.LocationId) || slot.MaxHP <= 0 || slot.MaxSP <= 0)
            {
                message = "Файл JSON не соответствует структуре сохранения Dreamward.";
                return false;
            }

            importedSlot = slot;
            message = $"Резервная копия {Path.GetFileName(filePath)} успешно проверена и загружена!";
            return true;
        }
        catch (JsonException)
        {
            message = "Ошибка импорта: файл JSON повреждён или содержит синтаксическую ошибку. Импорт безопасно отменён.";
            return false;
        }
        catch (Exception ex)
        {
            message = $"Ошибка чтения файла: {ex.Message}";
            return false;
        }
    }
}
