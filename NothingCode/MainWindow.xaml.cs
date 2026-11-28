using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using NothingCode.Models;
using NothingCode.Views;

namespace NothingCode;

public partial class MainWindow : Window
{
    private readonly CodeBuffer _buffer = new();
    private string? _currentFilePath;
    private bool _isHomeView = true;
    private bool _syncingText;
    private SmartToolsWindow? _smartWindow;

    public MainWindow()
    {
        InitializeComponent();
        UpdateViewState();
        UpdateLineNumbersAndStatus();
    }

    private void UpdateViewState()
    {
        HomeView.Visibility = _isHomeView ? Visibility.Visible : Visibility.Collapsed;
        EditorView.Visibility = _isHomeView ? Visibility.Collapsed : Visibility.Visible;

        BtnUndo.IsEnabled = _buffer.CanUndo;
        BtnRedo.IsEnabled = _buffer.CanRedo;
    }

    private void SyncTextBoxFromBuffer()
    {
        _syncingText = true;
        CodeTextBox.Text = _buffer.Text;
        CodeTextBox.CaretIndex = Math.Clamp(_buffer.CaretIndex, 0, CodeTextBox.Text.Length);
        _syncingText = false;
        UpdateLineNumbersAndStatus();
    }

    private void UpdateLineNumbersAndStatus()
    {
        int totalLines = _buffer.CountLines();
        int firstVisible = 0;
        if (CodeTextBox.IsLoaded && CodeTextBox.Visibility == Visibility.Visible)
        {
            int rawFirst = CodeTextBox.GetFirstVisibleLineIndex();
            if (rawFirst > 0) firstVisible = rawFirst;
        }

        var sb = new StringBuilder();
        for (int line = firstVisible + 1; line <= totalLines; line++)
        {
            if (sb.Length > 0) sb.Append('\n');
            sb.Append(line);
        }
        TxtLineNumbers.Text = sb.Length > 0 ? sb.ToString() : "1";

        var (caretLine, caretCol) = _buffer.GetLineAndColumn();
        TxtCaretPos.Text = $"Ln {caretLine}, Col {caretCol}";

        string label = string.IsNullOrEmpty(_currentFilePath)
            ? "untitled.c"
            : Path.GetFileName(_currentFilePath);
        TxtFileName.Text = label;

        TxtStatusBar.Text = $"Lines: {totalLines}   |   Chars: {_buffer.Text.Length}   |   UTF-8";
        BtnUndo.IsEnabled = _buffer.CanUndo;
        BtnRedo.IsEnabled = _buffer.CanRedo;

        _smartWindow?.RefreshStats();
    }

    private void OnHomeClick(object sender, RoutedEventArgs e)
    {
        _isHomeView = !_isHomeView;
        UpdateViewState();
        if (!_isHomeView)
        {
            SyncTextBoxFromBuffer();
            CodeTextBox.Focus();
        }
    }

    private void OnOpenEditorClick(object sender, RoutedEventArgs e)
    {
        _isHomeView = false;
        UpdateViewState();
        SyncTextBoxFromBuffer();
        CodeTextBox.Focus();
    }

    private void OnTabChanged(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        UpdateLineNumbersAndStatus();
    }

    private void OnSmartToolsClick(object sender, RoutedEventArgs e)
    {
        if (_smartWindow == null || !_smartWindow.IsLoaded)
        {
            _smartWindow = new SmartToolsWindow(_buffer, SyncTextBoxFromBuffer)
            {
                Owner = this
            };
            _smartWindow.Closed += (_, _) => _smartWindow = null;
            _smartWindow.Show();
        }
        else
        {
            _smartWindow.RefreshStats();
            _smartWindow.Focus();
        }
    }

    private void OnCodeTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncingText) return;
        _buffer.CaretIndex = CodeTextBox.CaretIndex;
        _buffer.SetText(CodeTextBox.Text, recordUndo: true);
        UpdateLineNumbersAndStatus();
    }

    private void OnSelectionChanged(object sender, RoutedEventArgs e)
    {
        if (_syncingText) return;
        _buffer.CaretIndex = CodeTextBox.CaretIndex;
        UpdateLineNumbersAndStatus();
    }

    private void OnEditorScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (Math.Abs(e.VerticalChange) > 0.01)
        {
            UpdateLineNumbersAndStatus();
        }
    }

    private void OnUndoClick(object sender, RoutedEventArgs e) => PerformUndo();
    private void OnRedoClick(object sender, RoutedEventArgs e) => PerformRedo();
    private void OnOpenFileClick(object sender, RoutedEventArgs e) => PerformOpenFile();
    private void OnSaveFileClick(object sender, RoutedEventArgs e) => PerformSaveFile();

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        _buffer.Clear();
        SyncTextBoxFromBuffer();
    }

    private void OnUndoExecuted(object sender, ExecutedRoutedEventArgs e) => PerformUndo();
    private void OnRedoExecuted(object sender, ExecutedRoutedEventArgs e) => PerformRedo();
    private void OnOpenExecuted(object sender, ExecutedRoutedEventArgs e) => PerformOpenFile();
    private void OnSaveExecuted(object sender, ExecutedRoutedEventArgs e) => PerformSaveFile();

    private void PerformUndo()
    {
        if (_buffer.Undo())
        {
            SyncTextBoxFromBuffer();
        }
    }

    private void PerformRedo()
    {
        if (_buffer.Redo())
        {
            SyncTextBoxFromBuffer();
        }
    }

    private void PerformOpenFile()
    {
        var dlg = new OpenFileDialog
        {
            Filter = "Code & Text (*.c;*.h;*.cpp;*.cs;*.lua;*.py;*.asm;*.txt;*.md)|*.c;*.h;*.cpp;*.cs;*.lua;*.py;*.asm;*.txt;*.md|All Files (*.*)|*.*"
        };
        if (dlg.ShowDialog(this) == true)
        {
            _buffer.LoadFromFile(dlg.FileName);
            _currentFilePath = dlg.FileName;
            _isHomeView = false;
            UpdateViewState();
            SyncTextBoxFromBuffer();
        }
    }

    private void PerformSaveFile()
    {
        var dlg = new SaveFileDialog
        {
            FileName = string.IsNullOrEmpty(_currentFilePath) ? "main.c" : Path.GetFileName(_currentFilePath),
            Filter = "C Source (*.c)|*.c|C# Source (*.cs)|*.cs|Header (*.h)|*.h|Text File (*.txt)|*.txt|All Files (*.*)|*.*"
        };
        if (dlg.ShowDialog(this) == true)
        {
            _buffer.SaveToFile(dlg.FileName);
            _currentFilePath = dlg.FileName;
            UpdateLineNumbersAndStatus();
        }
    }
}