using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using AudioPlayer.ViewModels;
using Microsoft.Win32;
using System.Drawing;
using System.Windows.Forms;

namespace AudioPlayer
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;
        private readonly NotifyIcon _notifyIcon;
        private bool _isExitRequested;

        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = _viewModel;

            var exePath = Process.GetCurrentProcess().MainModule?.FileName;
            var trayIcon = !string.IsNullOrWhiteSpace(exePath)
                ? System.Drawing.Icon.ExtractAssociatedIcon(exePath)
                : null;

            _notifyIcon = new NotifyIcon
            {
                Icon = trayIcon ?? SystemIcons.Application,
                Visible = false,
                Text = "Audio Auto Player"
            };

            var trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("Buka", null, (_, _) => RestoreFromTray());
            trayMenu.Items.Add("Keluar", null, (_, _) => ExitFromTray());
            _notifyIcon.ContextMenuStrip = trayMenu;
            _notifyIcon.DoubleClick += (_, _) => RestoreFromTray();

            Closed += (_, _) => _notifyIcon.Dispose();
        }

        private void AddAudioFile_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Audio Files|*.mp3;*.wav;*.wma;*.ogg|All Files|*.*",
                Multiselect = true,
                Title = "Pilih File Audio"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                _viewModel.AddAudioFilesToSelectedSchedule(openFileDialog.FileNames);
            }
        }

        private void RemoveAudioFile_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.RemoveLastAudioFileFromSelectedSchedule();
        }

        private void ReplaceAudioFile_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_viewModel.SelectedAudioFilePath))
            {
                return;
            }

            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Audio Files|*.mp3;*.wav;*.wma;*.ogg|All Files|*.*",
                Multiselect = false,
                Title = "Ganti File Audio Terpilih"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                _viewModel.ReplaceSelectedAudioFile(openFileDialog.FileName);
            }
        }

        private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_isExitRequested)
            {
                _notifyIcon.Visible = false;
                return;
            }

            if (_viewModel.Schedules.Any(s => s.IsActive))
            {
                var result = System.Windows.MessageBox.Show(
                    "Jadwal masih aktif. Minimalkan ke tray agar tetap berjalan?",
                    "Audio Auto Player",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    e.Cancel = true;
                    WindowState = WindowState.Minimized;
                    HideToTray();
                }
            }
        }

        private void Window_StateChanged(object? sender, EventArgs e)
        {
            if (WindowState == WindowState.Minimized)
            {
                HideToTray();
            }
            else if (WindowState == WindowState.Normal)
            {
                ShowInTaskbar = true;
            }
        }

        private void HideToTray()
        {
            ShowInTaskbar = false;
            Hide();
            _notifyIcon.Visible = true;
        }

        private void RestoreFromTray()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
            ShowInTaskbar = true;
            _notifyIcon.Visible = false;
        }

        private void ExitFromTray()
        {
            _isExitRequested = true;
            Close();
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            ExitFromTray();
        }
    }
}
