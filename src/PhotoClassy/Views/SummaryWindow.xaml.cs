using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PhotoClassy.Core.Engine;
using PhotoClassy.Core.Progress;
using PhotoClassy.Services;

namespace PhotoClassy.Views
{
    public partial class SummaryWindow : Window
    {
        private readonly Action _saveLog;
        private readonly Action _openTarget;

        public SummaryWindow(ClassificationResult result, Action saveLog, Action openTarget)
        {
            InitializeComponent();
            _saveLog = saveLog;
            _openTarget = openTarget;

            WindowTheme.Apply(this);
            MessageText.Text = result.CompletionMessage;
            switch (result.Status)
            {
                case RunStatus.Cancelled: SetBadge("Peach", "\uE7BA"); break;
                case RunStatus.Aborted: SetBadge("Rose", "\uE711"); break;
                default: SetBadge("Mint", "\uE73E"); break;
            }

            TotalTile.Content = $"{result.TotalFiles:N0}개";
            TransferredTile.Content = $"{result.Transferred:N0}개";
            DuplicatesTile.Content = $"{result.Duplicates:N0}개";
            FailedTile.Content = $"{result.Failed:N0}개";

            if (result.AlreadyInTarget > 0)
                AddRow("이미 있어 건너뛴 파일", $"{result.AlreadyInTarget:N0}개 (대상 폴더에 같은 파일 존재)");
            AddRow("건너뛴 파일", result.SkippedHiddenOrSystem > 0
                ? $"{result.Skipped:N0}개 (확장자 필터, 숨김/시스템 파일 {result.SkippedHiddenOrSystem:N0}개 포함)"
                : $"{result.Skipped:N0}개 (확장자 필터)");
            if (result.Renamed > 0)
                AddRow("이름이 변경된 파일", $"{result.Renamed:N0}개 (같은 파일명 존재)");
            if (result.FallbackDates > 0)
                AddRow("수정일/생성일로 분류", $"{result.FallbackDates:N0}개 (EXIF 촬영 시간 없음)");
            if (result.RemovedEmptyFolders > 0)
                AddRow("삭제한 빈 폴더", $"{result.RemovedEmptyFolders:N0}개 (이동 후 비게 된 소스 폴더)");

            AddRow("소요 시간", $"{TimeFormatter.Korean(result.Duration)} (평균 {TimeFormatter.PerFile(result.AveragePerFile)})");
            AddRow("시작", result.StartTime.ToString("yyyy-MM-dd HH:mm:ss"));
            AddRow("완료", result.EndTime.ToString("yyyy-MM-dd HH:mm:ss"));
        }

        private void SetBadge(string color, string glyph)
        {
            Badge.Background = (Brush)FindResource(color + "Brush");
            Glyph.Foreground = (Brush)FindResource(color + "TextBrush");
            Glyph.Text = glyph;
        }

        private void AddRow(string label, string value)
        {
            var row = DetailGrid.RowDefinitions.Count;
            DetailGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var labelBlock = new TextBlock
            {
                Text = label,
                Margin = new Thickness(0, 4, 20, 4),
                Foreground = (Brush)FindResource("MutedBrush")
            };
            var valueBlock = new TextBlock { Text = value, Margin = new Thickness(0, 4, 0, 4), TextWrapping = TextWrapping.Wrap };
            Grid.SetRow(labelBlock, row);
            Grid.SetRow(valueBlock, row);
            Grid.SetColumn(valueBlock, 1);
            DetailGrid.Children.Add(labelBlock);
            DetailGrid.Children.Add(valueBlock);
        }

        private void OnOpenTarget(object sender, RoutedEventArgs e) => _openTarget?.Invoke();

        private void OnSaveLog(object sender, RoutedEventArgs e) => _saveLog?.Invoke();

        private void OnOk(object sender, RoutedEventArgs e) => Close();
    }
}
