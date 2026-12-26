using System;
using System.ComponentModel;
using System.Windows;
using PhotoClassy.Core.Settings;
using PhotoClassy.Services;
using PhotoClassy.ViewModels;

namespace PhotoClassy.Views
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;

        public MainWindow()
        {
            InitializeComponent();
            WindowTheme.Apply(this);
            // 작은 화면에서는 작업 표시줄 위로 창이 다 보이게 한다.
            Height = Math.Max(MinHeight, Math.Min(Height, SystemParameters.WorkArea.Height - 20));
            _viewModel = new MainViewModel(new DialogService(this), SettingsService.ForInstallFolder());
            _viewModel.LogAdded += OnLogAdded;
            _viewModel.CloseRequested += (s, e) => Close();
            DataContext = _viewModel;
        }

        private void OnLogAdded(object sender, EventArgs e)
        {
            if (LogList.Items.Count > 0)
                LogList.ScrollIntoView(LogList.Items[LogList.Items.Count - 1]);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_viewModel.OnClosing())
                e.Cancel = true;
            base.OnClosing(e);
        }
    }
}
