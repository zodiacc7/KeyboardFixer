# KeyboardFixer (کیبورد فیکسر)

## فارسی

ابزار کوچک ویندوز برای اصلاح متنی که با چیدمان اشتباه کیبورد تایپ شده است.
متن را انتخاب کنید و میان‌بر را فشار دهید. متن انتخاب‌شده با همان متنی جایگزین می‌شود که همان کلیدها در چیدمان دیگر تولید می‌کردند.

مثال: `lk d; fvkhli ;,]; fvhd ,dkn,c ldo,hil` ← `من یک برنامه کوچک برای ویندوز میخواهم`

### امکانات
- کار با هر چیدمان کیبوردی که در ویندوز نصب است (نقشه‌ی کلیدها از خود ویندوز خوانده می‌شود و در کد ثابت نیست).
- منوی **درباره** (About) برای نمایش نسخه، توضیح و لنک پروژه.
- چند میان‌بر، که هر کدام یکی از این دو نوع است:
  - **دوطرفه:** بین دو چیدمان، با تشخیص خودکار جهت تبدیل.
  - **یک‌طرفه:** تبدیل هر متنی به یک زبان مقصد.
- تبدیل ارقام (فارسی ↔ انگلیسی) به‌صورت اختیاری.
- عوض کردن چیدمان کیبورد بعد از تبدیل (اختیاری).
- اجرا همراه ویندوز (برای همین کاربر، با کلید Run در رجیستری).
- تم روشن و تاریک، و رابط فارسی یا انگلیسی.
- محتوای کلیپ‌بورد قبل از کار پشتیبان‌گیری و بعد از آن بازگردانده می‌شود.

### پیش‌نیازها
- ویندوز ۱۰ یا ۱۱
- .NET Framework 4.8 (در ویندوز ۱۰ و ۱۱ از قبل نصب است)

برای اجرا نیازی به نصب‌کننده یا برنامه‌ی جانبی دیگری نیست.

### ساخت (Build)
روی ویندوز، با SDK دات‌نت:

```
dotnet build -c Release
```

فایل خروجی در `bin\Release\net48\KeyboardFixer.exe` قرار می‌گیرد.

### تنظیمات
تنظیمات در `%APPDATA%\KeyboardFixer\settings.ini` ذخیره می‌شود.

### نکته‌ها
- اگر برنامه‌ی پنجره‌ی فعال با دسترسی Administrator اجرا شده باشد، میان‌برها در آن کار نمی‌کنند، مگر اینکه KeyboardFixer هم با Administrator اجرا شده باشد.
- فایل exe امضا نشده است، پس ممکن است SmartScreen هنگام اجرای اول هشدار بدهد.

### لایسنس
هنوز مشخص نشده است. قبل از انتشار فایل LICENSE اضافه کنید.

---

## English

A small Windows tool that fixes text typed with the wrong keyboard layout.
Select the text and press a shortcut. The selection is replaced with the text the same keys would have produced on the other layout.

Example: `lk d; fvkhli ;,]; fvhd ,dkn,c ldo,hil` → `من یک برنامه کوچک برای ویندوز میخواهم`

### Features
- Works with any keyboard layout installed in Windows. Layout maps are read from Windows, not hard-coded.
- An **About** tab showing the version, description, author and project link.
- Multiple shortcuts, each either:
  - **Two-way:** between two layouts, direction detected automatically.
  - **One-way:** converts any text into a target layout.
- Optional digit conversion (Persian ↔ Latin digits).
- Optional keyboard layout switch after conversion.
- Start with Windows (per user, via the Run registry key).
- Light and dark theme, Persian and English UI.
- The clipboard is backed up and restored.

### Requirements
- Windows 10 or 11
- .NET Framework 4.8 (already included in Windows 10 and 11)

No installer or extra runtime is needed.

### Build
On Windows, with the .NET SDK:

```
dotnet build -c Release
```

The output is `bin\Release\net48\KeyboardFixer.exe`.

### Settings
Settings are stored in `%APPDATA%\KeyboardFixer\settings.ini`.

### Notes
- Shortcuts do not work in windows that run as administrator, unless KeyboardFixer also runs as administrator.
- The executable is not code-signed, so Windows SmartScreen may warn on first run.

### License
Released under the [MIT License](LICENSE).
