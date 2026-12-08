using System.Globalization;

namespace QuickDock.Services;

public static class LocalizationService
{
    private static readonly Dictionary<string, string[]> Text = new()
    {
        ["Settings"] = ["Sozlamalar", "Настройки", "Settings"],
        ["Close"] = ["Yopish", "Закрыть", "Close"],
        ["Appearance"] = ["Ko'rinish", "Внешний вид", "Appearance"],
        ["Theme"] = ["Interfeys mavzusi", "Тема интерфейса", "Interface theme"],
        ["Light"] = ["Yorug'", "Светлая", "Light"],
        ["Dark"] = ["Qorong'i", "Темная", "Dark"],
        ["Glass"] = ["Shisha", "Стекло", "Glass"],
        ["Language"] = ["Til", "Язык", "Language"],
        ["StandardIde"] = ["Standart IDE buyrug'i", "Команда IDE по умолчанию", "Default IDE command"],
        ["IdeExample"] = ["Masalan: code, cursor, rider yoki dasturning to'liq .exe yo'li", "Например: code, cursor, rider или полный путь к .exe", "Example: code, cursor, rider, or the full .exe path"],
        ["Browse"] = ["Ko'rish…", "Обзор…", "Browse…"],
        ["Startup"] = ["Windows yoqilganda avtomatik ishga tushsin", "Запускать вместе с Windows", "Start automatically with Windows"],
        ["Hotkey"] = ["Ctrl + Alt + Space bilan panelni ochish", "Открывать панель сочетанием Ctrl + Alt + Space", "Open the panel with Ctrl + Alt + Space"],
        ["ConfigFile"] = ["Sozlamalar fayli", "Файл настроек", "Settings file"],
        ["NoShortcut"] = ["Ilova yorliq yaratmaydi, faqat yo'llarni saqlaydi.", "Приложение не создает ярлыки, а только сохраняет пути.", "The app does not create shortcuts; it only stores paths."],
        ["Cancel"] = ["Bekor qilish", "Отмена", "Cancel"],
        ["Save"] = ["Saqlash", "Сохранить", "Save"],
        ["SelectIde"] = ["IDE dasturini tanlang", "Выберите приложение IDE", "Select an IDE application"],
        ["Applications"] = ["Dasturlar", "Программы", "Applications"],
        ["AllFiles"] = ["Barcha fayllar", "Все файлы", "All files"],
        ["AddTooltip"] = ["Qo'shish (fayl / papka)", "Добавить (файл / папку)", "Add (file / folder)"],
        ["SettingsTooltip"] = ["Sozlamalar", "Настройки", "Settings"],
        ["CloseTooltip"] = ["Yopish (Esc)", "Закрыть (Esc)", "Close (Esc)"],
        ["Search"] = ["Qidirish…", "Поиск…", "Search…"],
        ["Missing"] = ["YO'Q", "НЕТ", "MISSING"],
        ["FolderBadge"] = ["PAPKA", "ПАПКА", "FOLDER"],
        ["FileBadge"] = ["FAYL", "ФАЙЛ", "FILE"],
        ["Empty"] = ["Hozircha bo'sh", "Пока пусто", "Nothing here yet"],
        ["DragFiles"] = ["Fayl yoki papkani shu oynaga sudrab tashlang", "Перетащите файл или папку в это окно", "Drag a file or folder into this window"],
        ["OrPressAdd"] = ["yoki yuqoridagi « + » tugmasini bosing", "или нажмите кнопку « + » выше", "or press the « + » button above"],
        ["DropHere"] = ["Qo'yib yuboring", "Отпустите", "Drop here"],
        ["DropWillAdd"] = ["fayl yoki papka ro'yxatga qo'shiladi", "файл или папка будут добавлены в список", "the file or folder will be added to the list"],
        ["DefaultHint"] = ["Faylni sudrab tashlang  ·  Enter — ochish  ·  Esc — yopish", "Перетащите файл  ·  Enter — открыть  ·  Esc — закрыть", "Drop a file  ·  Enter to open  ·  Esc to close"],
        ["AddedItems"] = ["Qo'shildi: {0} ta element", "Добавлено: {0}", "Added {0} item(s)"],
        ["AlreadyAdded"] = ["Bu element allaqachon ro'yxatda", "Этот элемент уже в списке", "This item is already in the list"],
        ["FileNotFound"] = ["Fayl topilmadi: {0}", "Файл не найден: {0}", "File not found: {0}"],
        ["NowOpenInIde"] = ["Endi {0}'da ochiladi: {1}", "Теперь открывается в {0}: {1}", "Will now open in {0}: {1}"],
        ["NowOpenNormally"] = ["Endi oddiy ochiladi: {0}", "Теперь открывается обычно: {0}", "Will now open normally: {0}"],
        ["SelectFiles"] = ["Fayllarni tanlang", "Выберите файлы", "Select files"],
        ["SelectFolders"] = ["Papkalarni tanlang", "Выберите папки", "Select folders"],
        ["AddFile"] = ["Fayl qo'shish…", "Добавить файл…", "Add file…"],
        ["AddFolder"] = ["Papka qo'shish…", "Добавить папку…", "Add folder…"],
        ["Open"] = ["Ochish", "Открыть", "Open"],
        ["OpenWithIde"] = ["{0}'da ochish", "Открыть в {0}", "Open in {0}"],
        ["SetDefaultIde"] = ["Asosiy IDE'da ochilsin", "Открывать в IDE по умолчанию", "Open with the default IDE"],
        ["NormalOpenRemoveIde"] = ["Oddiy ochish (IDE'ni o'chirish)", "Открывать обычно (отключить IDE)", "Open normally (disable IDE)"],
        ["OpenInIdeDefault"] = ["IDE'da ochilsin (asosiy)", "Открывать в IDE (по умолчанию)", "Open in IDE (default)"],
        ["OpenInIde"] = ["IDE'da ochish", "Открыть в IDE", "Open in IDE"],
        ["Reveal"] = ["Explorer'da ko'rsatish", "Показать в проводнике", "Show in Explorer"],
        ["Rename"] = ["Nomini o'zgartirish", "Переименовать", "Rename"],
        ["Remove"] = ["Ro'yxatdan olib tashlash", "Удалить из списка", "Remove from list"],
        ["Deleted"] = ["O'chirildi: {0}", "Удалено: {0}", "Removed: {0}"],
        ["PromptName"] = ["Nomini o'zgartirish", "Переименовать", "Rename"],
        ["TrayTooltip"] = ["QuickDock — loyihalar va fayllar", "QuickDock — проекты и файлы", "QuickDock — projects and files"],
        ["TrayOpen"] = ["Panelni ochish", "Открыть панель", "Open panel"],
        ["TraySettings"] = ["Sozlamalar…", "Настройки…", "Settings…"],
        ["TrayFolder"] = ["Sozlamalar papkasi", "Папка настроек", "Settings folder"],
        ["TrayStartup"] = ["Windows bilan ishga tushish", "Запускать вместе с Windows", "Start with Windows"],
        ["TrayExit"] = ["Chiqish", "Выход", "Exit"],
        ["UpdateAvailable"] = ["Yangi versiya: v{0}", "Доступна версия: v{0}", "Update available: v{0}"],
        ["DownloadUpdate"] = ["Yangilash", "Обновить", "Download update"],
        ["DownloadingUpdate"] = ["Yuklanmoqda… {0}%", "Загрузка… {0}%", "Downloading… {0}%"],
        ["UpdateReady"] = ["Yangilanish tayyor (v{0})", "Обновление готово (v{0})", "Update ready (v{0})"],
        ["RestartToUpdate"] = ["Restart to update", "Restart to update", "Restart to update"],
        ["VersionLabel"] = ["Versiya: v{0}", "Версия: v{0}", "Version: v{0}"],
        ["CheckUpdates"] = ["Yangilanishni tekshirish", "Проверить обновления", "Check for updates"],
        ["CheckingUpdates"] = ["Tekshirilmoqda…", "Проверка…", "Checking…"],
        ["UpToDate"] = ["Eng so'nggi versiya o'rnatilgan", "Установлена последняя версия", "You're up to date"],
        ["UpdateDevNote"] = ["Auto-update faqat o'rnatilgan ilovada ishlaydi", "Автообновление работает только в установленной версии", "Auto-update works only in installed builds"]
    };

    private static int _languageIndex;

    public static string LanguageCode => _languageIndex switch { 1 => "ru", 2 => "en", _ => "uz" };

    public static void SetLanguage(string? language)
    {
        _languageIndex = language?.ToLowerInvariant() switch
        {
            "ru" or "русский" => 1,
            "en" or "english" => 2,
            _ => 0
        };
    }

    public static string Get(string key, params object?[] values)
    {
        if (!Text.TryGetValue(key, out var translations))
            return key;

        var value = translations[_languageIndex];
        return values.Length == 0 ? value : string.Format(CultureInfo.CurrentCulture, value, values);
    }
}
