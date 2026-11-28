using System;
using System.Windows;
using NothingCode.Models;

namespace NothingCode.Views;

public partial class SmartToolsWindow : Window
{
    private readonly CodeBuffer _buffer;
    private readonly Action? _onBufferMutated;

    public SmartToolsWindow(CodeBuffer buffer, Action? onBufferMutated = null)
    {
        InitializeComponent();
        _buffer = buffer;
        _onBufferMutated = onBufferMutated;
        RefreshStats("Buffer scanned.");
    }

    public void RefreshStats(string? statusMessage = null)
    {
        CodeStats stats = _buffer.Analyze();
        TxtLines.Text = $"{stats.LineCount} lines";
        TxtWords.Text = $"{stats.WordCount} words";
        TxtBraces.Text = stats.BraceBalance >= 0 ? $"+{stats.BraceBalance}" : $"{stats.BraceBalance}";
        TxtBraces.Foreground = stats.BraceBalance == 0
            ? (System.Windows.Media.Brush)FindResource("AccentBlueText")
            : System.Windows.Media.Brushes.Gold;

        TxtNonEmpty.Text = $"Non-empty lines : {stats.NonEmptyLines}";
        TxtChars.Text = $"Character count : {stats.CharCount}";
        TxtTodos.Text = $"TODO / FIXME    : {stats.TodoCount}";

        if (!string.IsNullOrWhiteSpace(statusMessage))
        {
            TxtStatus.Text = statusMessage;
        }
    }

    private void OnScanClick(object sender, RoutedEventArgs e)
    {
        RefreshStats("Refreshed buffer metrics.");
    }

    private void OnTrimClick(object sender, RoutedEventArgs e)
    {
        _buffer.TrimTrailingWhitespace();
        _onBufferMutated?.Invoke();
        RefreshStats("Trimmed trailing spaces and tabs across all lines.");
    }

    private void OnTabsToSpacesClick(object sender, RoutedEventArgs e)
    {
        _buffer.ConvertTabsToSpaces(4);
        _onBufferMutated?.Invoke();
        RefreshStats("Converted tab characters to 4 spaces.");
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}