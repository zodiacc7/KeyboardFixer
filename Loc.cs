using System.Collections.Generic;

// All UI strings in Persian (index 0) and English (index 1).
static class Loc
{
    public static bool En;

    static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
    {
        {"title", new[]{"تنظیمات KeyboardFixer", "KeyboardFixer Settings"}},
        {"subtitle", new[]{"تبدیل متن انتخاب‌شده بین چیدمان‌های نصب‌شده ویندوز", "Convert selected text between installed keyboard layouts"}},
        {"title_short", new[]{"تنظیمات", "Settings"}},
        {"group_general", new[]{"تنظیمات عمومی", "General settings"}},
        {"tab_general", new[]{"عمومی", "General"}},
        {"tab_rules", new[]{"میان‌برها", "Shortcuts"}},
        {"startup", new[]{"شروع خودکار همراه ویندوز", "Start with Windows"}},
        {"digits", new[]{"تبدیل ارقام (۰۱۲ ↔ 012)", "Convert digits (۰۱۲ ↔ 012)"}},
        {"switch", new[]{"بعد از تبدیل، چیدمان کیبورد هم عوض شود", "Switch keyboard layout after conversion"}},
        {"appearance", new[]{"ظاهر و زبان", "Appearance and language"}},
        {"lang", new[]{"زبان برنامه", "App language"}},
        {"theme", new[]{"تم", "Theme"}},
        {"theme_light", new[]{"روشن", "Light"}},
        {"theme_dark", new[]{"تاریک", "Dark"}},
        {"note_general", new[]{"میان‌برها در تب «میان‌برها» تعریف می‌شوند. هر میان‌بر یک جفت زبان یا یک زبان مقصد دارد و جهت تبدیل خودکار تشخیص داده می‌شود.", "Shortcuts are defined in the Shortcuts tab. Each one uses a pair of languages or a target language, and the direction is detected automatically."}},
        {"rules_heading", new[]{"میان‌برهای تبدیل", "Conversion shortcuts"}},
        {"col_hotkey", new[]{"میان‌بر", "Shortcut"}},
        {"col_type", new[]{"نوع تبدیل", "Conversion"}},
        {"col_status", new[]{"وضعیت", "Status"}},
        {"status_on", new[]{"فعال", "On"}},
        {"status_off", new[]{"غیرفعال", "Off"}},
        {"add", new[]{"افزودن", "Add"}},
        {"edit", new[]{"ویرایش", "Edit"}},
        {"delete", new[]{"حذف", "Delete"}},
        {"rules_hint", new[]{"با دوبار کلیک روی هر ردیف ویرایشش کنید. اگر میان‌بری با برنامه‌ی دیگری تداخل داشته باشد، هنگام ذخیره هشدار داده می‌شود.", "Double-click a row to edit it. If a shortcut conflicts with another app, you will be warned when saving."}},
        {"save", new[]{"ذخیره", "Save"}},
        {"cancel", new[]{"انصراف", "Cancel"}},
        {"pair_prefix", new[]{"دوطرفه: ", "Two-way: "}},
        {"oneway_prefix", new[]{"تبدیل به ", "Convert to "}},
        {"not_installed", new[]{"(نصب نشده) ", "(not installed) "}},
        {"delete_confirm", new[]{"این میان‌بر حذف شود؟", "Delete this shortcut?"}},
        {"failed", new[]{"این میان‌برها ثبت نشدند؛ احتمالاً برنامه‌ی دیگری از آن‌ها استفاده می‌کند:", "These shortcuts could not be registered, probably because another app uses them:"}},
        {"dlg_new", new[]{"میان‌بر جدید", "New shortcut"}},
        {"dlg_edit", new[]{"ویرایش میان‌بر", "Edit shortcut"}},
        {"mode", new[]{"نوع تبدیل", "Conversion type"}},
        {"mode_pair", new[]{"دوطرفه: بین دو زبان (جهت خودکار)", "Two-way: between two languages (auto direction)"}},
        {"mode_pair_short", new[]{"دوطرفه", "Two-way"}},
        {"mode_one_short", new[]{"یک‌طرفه", "One-way"}},
        {"mode_one", new[]{"یک‌طرفه: هر متن ← زبان مقصد", "One-way: any text → target language"}},
        {"lang1", new[]{"زبان اول", "First language"}},
        {"target", new[]{"زبان مقصد", "Target language"}},
        {"lang2", new[]{"زبان دوم", "Second language"}},
        {"hotkey", new[]{"میان‌بر", "Shortcut"}},
        {"hotkey_hint", new[]{"Ctrl / Alt / Shift همراه یک کلید را فشار دهید.", "Press Ctrl / Alt / Shift together with a key."}},
        {"enabled", new[]{"این میان‌بر فعال باشد", "Enable this shortcut"}},
        {"err_lang", new[]{"زبان را انتخاب کنید.", "Choose a language."}},
        {"err_same", new[]{"دو زبان باید با هم فرق داشته باشند.", "The two languages must be different."}},
        {"err_hotkey", new[]{"میان‌بر را تعیین کنید.", "Set a shortcut."}},
        {"tray_settings", new[]{"تنظیمات", "Settings"}},
        {"tray_exit", new[]{"خروج کامل", "Exit"}},
        {"tab_about", new[]{"درباره", "About"}},
        {"about_version", new[]{"نسخه ", "Version "}},
        {"about_desc", new[]{"ابزار کوچک ویندوز برای اصلاح متنی که با چیدمان اشتباه کیبورد تایپ شده است. متن را انتخاب کنید و میان‌بر را فشار دهید؛ متن انتخاب‌شده با همان متنی جایگزین می‌شود که همین کلیدها در چیدمان دیگر تولید می‌کنند.", "A small Windows tool that fixes text typed with the wrong keyboard layout. Select the text and press a shortcut: the selection is replaced with the text the same keys would produce on another layout."}},
        {"about_author", new[]{"تهیه‌شده توسط ", "Made by "}},
        {"about_author_name", new[]{"زودیاک‌سی", "zodiacc7"}},
        {"about_repo", new[]{"کدهای برنامه در گیت‌هاب:", "Source code on GitHub:"}},
    };

    public static string S(string key)
    {
        string[] v;
        return T.TryGetValue(key, out v) ? v[En ? 1 : 0] : key;
    }
}
