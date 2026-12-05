# QuickDock

Windows uchun kichik **tray-launcher**: dars fayllari, papkalar va loyihalarni
панель задач (system tray) dan **bitta click** bilan ochadi. Hech qanday yarlik
(shortcut) yaratmaydi — faqat yo'llarni eslab qoladi.

---

## Tez boshlash

1. `dist\QuickDock.exe` faylini o'zingizga qulay doimiy papkaga ko'chiring
   (masalan `D:\Tools\QuickDock\`).
2. `QuickDock.exe` ni ikki marta bosing.
   - Oyna ochilmaydi — ilova faqat tray'da paydo bo'ladi.
   - Windows bilan avtomatik ishga tushish yoqiladi (Sozlamalardan o'chirish mumkin).
3. Tray ikonkani bosing (chap click) — panel ochiladi.

> **Muhim:** Windows 11 da yangi ilova tray ikonkalari odatda **"yashirin ikonkalar"**
> (`^` belgisi) ichida turadi. Uni taskbar'ga chiqarish uchun:
> `^` ni bosing → QuickDock ikonkasini sichqoncha bilan **taskbar ustiga sudrab tashlang**.
> Shundan keyin u doim ko'rinib turadi.

---

## Foydalanish

| Amal | Natija |
|---|---|
| Tray ikonka — chap click | Panelni ochadi / yopadi |
| `Ctrl + Alt + Space` | Panelni ochadi / yopadi (istalgan dasturda) |
| Elementga chap click | Fayl → standart dasturda, papka → Explorer'da, IDE element → IDE'da ochiladi |
| Fayl/papkani panelga sudrab tashlash | Ro'yxatga qo'shiladi |
| `+` tugmasi | "Fayl qo'shish…" / "Papka qo'shish…" |
| Elementda o'ng click | Ochish · IDE'da ochish · IDE'da ochilsin (asosiy) · Explorer'da ko'rsatish · Nomini o'zgartirish · O'chirish |
| Elementni sudrab ko'chirish | Ro'yxatdagi tartibini o'zgartirish |
| Qidiruv maydoni | Yozish bilan filtrlaydi, `Enter` — birinchi natijani ochadi |
| `↑` / `↓` | Ro'yxat bo'ylab yurish |
| `Esc` | Panelni yopadi |

Panel fokusni yo'qotganda yoki `Esc` bosilganda avtomatik yopiladi.
Panel har doim **tray yonida** — taskbar ustida, o'ng pastki burchakda ochiladi
(Windows'ning o'z flyout'lari kabi), shuning uchun sichqonchani boshqa joyga
olib o'tish shart emas.

### "IDE'da ochilsin (asosiy)" nima beradi?

Oddiy holatda papka chap click bilan Explorer'da ochiladi. Agar biror papka
(masalan kod loyihasi) doim IDE'da ochilishini xohlasangiz:
o'ng click → **"IDE'da ochilsin (asosiy)"**. Shundan keyin chap click o'sha
papkani to'g'ridan-to'g'ri IDE'da ochadi. Qaytarish uchun yana shu bandni bosing.

---

## Sozlamalar

Tray ikonka → o'ng click → **Sozlamalar…**

- **Ko'rinish** — uchta mavzu:
  - **Light** — ochiq, tekis fon.
  - **Dark** — qorong'i, tekis fon ("oddiy" dark).
  - **Glass** — shisha effekti: panel ortidagi ish stoli **haqiqiy blur** bilan
    ko'rinadi. `Tint` bilan shisha qorong'i yoki ochiq bo'ladi.
- **Glassmorphism (blur)** — yoqib/o'chirib qo'yish mumkin. O'chirilganda Glass
  mavzusi oddiy tekis panelga aylanadi (tanlangan `Tint` rangi bilan).
- **Standart IDE buyrug'i** — `code` (VS Code), `cursor`, `rider`, yoki `.exe` ning
  to'liq yo'li. `Ko'rish…` tugmasi bilan dasturni tanlash mumkin.
- **Windows yoqilganda avtomatik ishga tushsin** — `HKCU\...\Run` orqali, admin
  huquqi talab qilmaydi.
- **Ctrl + Alt + Space** — global hotkey'ni yoqish / o'chirish.

Mavzu tanlanganda darhol ko'rinadi (jonli ko'rinish); **Bekor qilish** bosilsa
avvalgi mavzuga qaytadi.

Tray menyusida yana: **Panelni ochish**, **Sozlamalar papkasi**, **Chiqish**.

---

## Fayllar qayerda saqlanadi

```
%APPDATA%\QuickDock\settings.json     ← barcha elementlar va sozlamalar
%APPDATA%\QuickDock\error.log         ← xatolar (bo'lsa)
```

`settings.json` oddiy matn — zaxira nusxasini olish yoki boshqa kompyuterga
ko'chirish oson. Ilova ishlab turganida faylni qo'lda tahrirlasangiz, ilovani
qayta ishga tushiring (Chiqish → exe ni qayta ochish).

---

## O'zingiz uchun qayta qurish (build)

Talab: **.NET 8 SDK** (`winget install Microsoft.DotNet.SDK.8`).

```powershell
# loyiha papkasida:
.\build.ps1
```

Natija: `dist\QuickDock.exe` — bitta fayl, o'zi bilan .NET runtime'ni olib yuradi
(~63 MB), hech narsa o'rnatish shart emas.

Faqat debug uchun:

```powershell
dotnet run --project .\QuickDock\QuickDock.csproj
```

Ikonkani qayta yaratish (kerak bo'lsa):

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\make-icon.ps1
```

---

## Loyiha tuzilishi

```
QuickDock/
  App.xaml(.cs)              — ishga tushish, bitta nusxa nazorati, tray/hotkey
  Models/                    — LauncherItem, AppSettings
  Services/
    StorageService.cs        — settings.json o'qish/yozish
    LaunchService.cs         — fayl/papka/IDE ochish
    IconService.cs           — Windows'dan haqiqiy fayl ikonkasini olish
    StartupService.cs        — Windows bilan avtomatik ishga tushish
    HotkeyService.cs         — Ctrl+Alt+Space
    ThemeService.cs          — Light / Dark / Glass palitrasini almashtirish
    BackdropService.cs       — panel ortidagi ish stolini suratga olib blur qilish
  Tray/TrayIconHost.cs       — tray ikonka va menyu
  ViewModels/                — ro'yxat elementi ko'rinishi
  Views/
    PanelWindow.xaml(.cs)    — asosiy panel (drag & drop, qidiruv, tartib)
    SettingsWindow.xaml(.cs) — sozlamalar (mavzu tanlash)
    PromptWindow.xaml(.cs)   — nomini o'zgartirish oynasi
  Theme/
    Shared.xaml              — umumiy stillar (DynamicResource)
    Light.xaml               — ochiq palitra
    Dark.xaml                — qorong'i palitra
    GlassLight.xaml          — shisha + ochiq tint
    GlassDark.xaml           — shisha + qorong'i tint
tools/make-icon.ps1          — app.ico generatori
build.ps1                    — single-file exe yig'ish
```

---

## Muammolarni hal qilish

**Fayl "YO'Q" deb ko'rsatildi** — fayl ko'chirilgan yoki o'chirilgan. Elementni
o'ng click → O'chirish, so'ng yangi yo'lni qo'shing.

**`.odt` / `.docx` ochilmayapti** — Windows'da bu kengaytma uchun standart dastur
tanlanmagan. Faylni bir marta Explorer'dan ochib, "har doim shu dasturda ochish"
ni belgilang.

**IDE ochilmayapti** — Sozlamalarda IDE buyrug'i to'g'riligini tekshiring.
VS Code uchun `code` ishlashi kerak (VS Code o'rnatilganda PATH'ga qo'shiladi).
Ishonchliroq usul: `Ko'rish…` bilan `Code.exe` ni to'liq yo'lini tanlang.

**Panel ochilmayapti** — Windows'da `Ctrl+Alt+Space` boshqa dastur tomonidan
band bo'lishi mumkin; Sozlamalardan hotkey'ni o'chirib, tray'dan foydalaning.

**Tray ikonka ko'rinmayapti** — `^` (yashirin ikonkalar) ichida bo'lishi mumkin,
uni taskbar'ga sudrab chiqaring.
