using System;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using PhotoClassy.Core.Engine;
using PhotoClassy.Views;

namespace PhotoClassy.Services
{
    public class DialogService : IDialogService
    {
        private readonly Window _owner;

        public DialogService(Window owner)
        {
            _owner = owner;
        }

        public string PickFolder(string description, string initialFolder)
        {
            using (var dialog = new System.Windows.Forms.FolderBrowserDialog())
            {
                dialog.Description = description;
                dialog.ShowNewFolderButton = true;
                if (!string.IsNullOrWhiteSpace(initialFolder) && Directory.Exists(initialFolder))
                    dialog.SelectedPath = initialFolder;

                return dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK ? dialog.SelectedPath : null;
            }
        }

        public string PickLogSavePath(string defaultFileName)
        {
            var dialog = new SaveFileDialog
            {
                Title = "로그 저장",
                FileName = defaultFileName,
                Filter = "텍스트 파일 (*.txt)|*.txt|모든 파일 (*.*)|*.*",
                DefaultExt = ".txt"
            };
            return dialog.ShowDialog(_owner) == true ? dialog.FileName : null;
        }

        public void ShowInfo(string message) => ShowMessage(MessageKind.Info, message);

        public void ShowWarning(string message) => ShowMessage(MessageKind.Warning, message);

        public void ShowError(string message) => ShowMessage(MessageKind.Error, message);

        public bool Confirm(string message) => ShowMessage(MessageKind.Question, message);

        private bool ShowMessage(MessageKind kind, string message) =>
            new MessageWindow(kind, message) { Owner = _owner }.ShowDialog() == true;

        public bool AskDeleteDuplicates(int duplicateCount, string duplicatesFolder)
        {
            var window = new DuplicateConfirmWindow(duplicateCount, duplicatesFolder) { Owner = _owner };
            return window.ShowDialog() == true;
        }

        public void ShowSummary(ClassificationResult result, Action saveLog, Action openTarget)
        {
            var window = new SummaryWindow(result, saveLog, openTarget) { Owner = _owner };
            window.ShowDialog();
        }
    }
}
