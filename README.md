# AudioAutoPlayer

Windows desktop app untuk memutar audio terjadwal secara otomatis.

## Fitur

- Jadwal audio harian pada jam tertentu
- Banyak file audio per jadwal (diputar berurutan)
- Berjalan di background (minimize)
- Auto-run saat Windows startup
- Konfigurasi tersimpan di `%APPDATA%\AudioPlayer\settings.json`

## Teknologi

- .NET 10 WPF
- NAudio
- Windows Registry (auto-run)

## Menjalankan

```bash
dotnet build
dotnet run --project AudioPlayer/AudioPlayer.csproj
```

## Installer

```powershell
# Jalankan dari root project dengan Run as Administrator
./Installer/install.ps1
```

Installer profesional (single EXE setup) dengan Inno Setup:

1. Install Inno Setup (pastikan `ISCC` ada di PATH)
2. Jalankan:

```powershell
./Installer/build-installer.ps1 -Configuration Release -Version 1.0.0
```

Output:

- `Installer/AudioAutoPlayer-Setup.exe`

Opsi untuk uji lokal tanpa admin:

```powershell
./Installer/install.ps1 -SkipAdminCheck -NoShortcut -InstallPath "C:\temp\AudioAutoPlayer"
```

## Struktur Proyek

- `AudioPlayer/Models` model data
- `AudioPlayer/Services` service playback/schedule/storage
- `AudioPlayer/ViewModels` MVVM binding logic
- `AudioPlayer/MainWindow.xaml` UI utama
