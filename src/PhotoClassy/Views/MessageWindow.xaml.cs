using System.Windows;
using System.Windows.Media;
using PhotoClassy.Services;

namespace PhotoClassy.Views
{
    public enum MessageKind
    {
        Info,
        Warning,
        Error,
        Question
    }

    /// <summary>앱 테마를 따르는 메시지 창. Question 이면 예/아니요, 그 외에는 확인 버튼만 표시한다.</summary>
    public partial class MessageWindow : Window
    {
        public MessageWindow(MessageKind kind, string message)
        {
            InitializeComponent();
            WindowTheme.Apply(this);
            MessageText.Text = message;

            switch (kind)
            {
                case MessageKind.Warning: SetBadge("Peach", "\uE7BA"); break;
                case MessageKind.Error: SetBadge("Rose", "\uE711"); break;
                case MessageKind.Question: SetBadge("Sky", "\uE897"); break;
                default: SetBadge("Mint", "\uE73E"); break;
            }

            if (kind == MessageKind.Question)
            {
                NoButton.IsCancel = true;
            }
            else
            {
                NoButton.Visibility = Visibility.Collapsed;
                YesButton.Content = "확인";
                YesButton.IsCancel = true;
            }
        }

        private void SetBadge(string color, string glyph)
        {
            Badge.Background = (Brush)FindResource(color + "Brush");
            Glyph.Foreground = (Brush)FindResource(color + "TextBrush");
            Glyph.Text = glyph;
        }

        private void OnYes(object sender, RoutedEventArgs e) => DialogResult = true;

        private void OnNo(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
