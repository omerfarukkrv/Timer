#nullable enable
using System;
using System.Media;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace timer
{
    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer _timer = new();
        private TimeSpan _time;
        private EditMode _editMode = EditMode.None;
        private Forms.NotifyIcon? _trayIcon;

        private enum EditMode { None, Minute, Second }

        public MainWindow()
        {
            InitializeComponent();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += Timer_Tick;
            InitTray();
        }

        // ================= TRAY (SİSTEM TEPSİSİ) =================
        private void InitTray()
        {
            _trayIcon = new Forms.NotifyIcon
            {
                Icon = System.Drawing.SystemIcons.Information,
                Visible = true,
                Text = "Glass Timer"
            };

            _trayIcon.DoubleClick += (_, _) => ShowApp();

            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add("Aç", null, (_, _) => ShowApp());
            menu.Items.Add("Çıkış", null, (_, _) => ShutdownApp());

            _trayIcon.ContextMenuStrip = menu;
        }

        private void ShowApp()
        {
            this.Show();
            this.WindowState = WindowState.Normal;
            this.Activate();
        }

        // ================= ZAMANLAYICI MANTIĞI =================
        private void Timer_Tick(object? sender, EventArgs e)
        {
            if (_time.TotalSeconds > 0)
            {
                _time = _time.Subtract(TimeSpan.FromSeconds(1));
                UpdateDisplay();
            }
            else
            {
                _timer.Stop();
                InputPanel.Visibility = Visibility.Visible;
                ClearHighlight();
                PlayAlarm();
            }
        }

        private void UpdateDisplay()
        {
            // Saat varsa HH:mm:ss, yoksa mm:ss göster
            string format = _time.TotalHours >= 1 ? @"hh\:mm\:ss" : @"mm\:ss";
            string timeString = _time.ToString(format);

            TimerText.Text = timeString;

            if (_trayIcon != null)
                _trayIcon.Text = $"Kalan Süre: {timeString}";
        }

        private void PlayAlarm()
        {
            SystemSounds.Exclamation.Play();
            _trayIcon?.ShowBalloonTip(3000, "Süre Doldu ⏰", "Zamanlayıcı tamamlandı.", Forms.ToolTipIcon.Info);
            MessageBox.Show("Süre Doldu!", "Zamanlayıcı", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // ================= BUTON AKSİYONLARI =================
        private void Start_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(MinuteText.Text, out int mins) && int.TryParse(SecondText.Text, out int secs))
            {
                // Artık 60 dakikayı aşan girişleri TimeSpan otomatik olarak saate çevirir
                _time = TimeSpan.FromMinutes(mins) + TimeSpan.FromSeconds(secs);

                if (_time.TotalSeconds <= 0) return;

                UpdateDisplay();
                InputPanel.Visibility = Visibility.Collapsed;
                _timer.Start();
            }
        }

        private void Stop_Click(object sender, RoutedEventArgs e)
        {
            _timer.Stop();
            InputPanel.Visibility = Visibility.Visible;
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            _timer.Stop();
            _time = TimeSpan.Zero;
            MinuteText.Text = "00";
            SecondText.Text = "00";
            TimerText.Text = "00:00";
            InputPanel.Visibility = Visibility.Visible;
            ClearHighlight();
        }

        // ================= DÜZENLEME MODLARI =================
        private void Minute_Click(object sender, MouseButtonEventArgs e)
        {
            _editMode = EditMode.Minute;
            HighlightActiveEdit();
        }

        private void Second_Click(object sender, MouseButtonEventArgs e)
        {
            _editMode = EditMode.Second;
            HighlightActiveEdit();
        }

        private void HighlightActiveEdit()
        {
            if (_editMode == EditMode.Minute)
                SetHighlight(MinuteBorder, SecondBorder);
            else if (_editMode == EditMode.Second)
                SetHighlight(SecondBorder, MinuteBorder);
        }

        private static void SetHighlight(System.Windows.Controls.Border active, System.Windows.Controls.Border inactive)
        {
            active.Opacity = 1;
            inactive.Opacity = 0.3;
            active.Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255));
            inactive.Background = Brushes.Transparent;
            active.Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 0, Color = Colors.White, Opacity = 0.5 };
            inactive.Effect = null;
        }

        private void ClearHighlight()
        {
            MinuteBorder.Opacity = 0.3;
            SecondBorder.Opacity = 0.3;
            MinuteBorder.Background = Brushes.Transparent;
            SecondBorder.Background = Brushes.Transparent;
            MinuteBorder.Effect = null;
            SecondBorder.Effect = null;
            _editMode = EditMode.None;
        }

        // ================= KLAVYE GİRİŞİ =================
        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) Stop_Click(sender, e);
            if (_editMode == EditMode.None) return;

            int? digit = e.Key switch
            {
                >= Key.D0 and <= Key.D9 => e.Key - Key.D0,
                >= Key.NumPad0 and <= Key.NumPad9 => e.Key - Key.NumPad0,
                _ => null
            };

            if (digit.HasValue) UpdateInputText(digit.Value);
        }

        private void UpdateInputText(int digit)
        {
            if (_editMode == EditMode.Minute)
            {
                // Mevcut metni al, yeni rakamı sona ekle, en fazla 3 hane tut (Örn: 120)
                string current = MinuteText.Text == "00" ? "" : MinuteText.Text;
                string combined = current + digit.ToString();

                if (combined.Length > 3) combined = combined.Substring(combined.Length - 3);

                MinuteText.Text = combined.PadLeft(2, '0');
            }
            else if (_editMode == EditMode.Second)
            {
                // Saniye max 59 olabilir, 2 hane yeterli
                string current = SecondText.Text == "00" ? "" : SecondText.Text;
                string combined = (current.Length >= 2 ? current.Substring(1) : current) + digit.ToString();

                int sec = int.Parse(combined);
                if (sec > 59) sec = 59;
                SecondText.Text = sec.ToString("D2");
            }

            // Gerçek zamanlı önizleme
            if (int.TryParse(MinuteText.Text, out int m) && int.TryParse(SecondText.Text, out int s))
            {
                TimeSpan preview = TimeSpan.FromMinutes(m) + TimeSpan.FromSeconds(s);
                TimerText.Text = preview.TotalHours >= 1 ? preview.ToString(@"hh\:mm\:ss") : preview.ToString(@"mm\:ss");
            }
        }

        private void Highlight_MouseEnter(object sender, MouseEventArgs e)
        {
            if (_editMode != EditMode.None) return;
            if (sender == MinuteText) SetHighlight(MinuteBorder, SecondBorder);
            else if (sender == SecondText) SetHighlight(SecondBorder, MinuteBorder);
        }

        private void Highlight_MouseLeave(object sender, MouseEventArgs e)
        {
            if (_editMode == EditMode.None) ClearHighlight();
        }

        // ================= PENCERE YÖNETİMİ =================
        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            e.Cancel = true;
            this.Hide();
        }

        private void Close_Click(object sender, RoutedEventArgs e) => this.Hide();

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            try { DragMove(); } catch { }
        }

        private void ShutdownApp()
        {
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            Application.Current.Shutdown();
        }
    }
}