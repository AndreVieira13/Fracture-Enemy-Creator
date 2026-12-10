using System;
using System.IO;
using System.Text;
using System.Windows;
using EnemyCreator.Models;
using EnemyCreator.ViewModels;
using Microsoft.Win32;

namespace EnemyCreator;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainViewModel();
        DataContext = _viewModel;
    }

    private void OnCopyMarkdownClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(_viewModel.MarkdownPreview);
            _viewModel.StatusMessage = $"Copied Markdown for '{_viewModel.Enemy.Name}' to clipboard.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not copy to clipboard:\n{ex.Message}", "Clipboard Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OnExportMarkdownClick(object sender, RoutedEventArgs e)
    {
        var suggestedName = MarkdownExporter.SanitizeFileName(_viewModel.Enemy.Name);
        var dialog = new SaveFileDialog
        {
            Title = "Export Enemy to Markdown",
            Filter = "Markdown files (*.md)|*.md|All files (*.*)|*.*",
            DefaultExt = ".md",
            FileName = $"{suggestedName}.md"
        };

        if (dialog.ShowDialog(this) != true) return;

        try
        {
            var markdown = MarkdownExporter.Generate(_viewModel.Enemy);
            File.WriteAllText(dialog.FileName, markdown, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            _viewModel.StatusMessage = $"Exported Markdown to {dialog.FileName}";
            MessageBox.Show(
                this,
                $"Exported enemy Markdown to:\n{dialog.FileName}",
                "Export Complete",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not export Markdown:\n{ex.Message}", "Export Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
