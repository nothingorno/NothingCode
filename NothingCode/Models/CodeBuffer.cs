using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace NothingCode.Models;

public sealed record CodeStats(
    int LineCount,
    int NonEmptyLines,
    int CharCount,
    int WordCount,
    int TodoCount,
    int BraceBalance
);

public sealed class CodeBuffer
{
    private const int MaxUndoSteps = 128;

    private readonly Stack<string> _undo = new();
    private readonly Stack<string> _redo = new();

    public string Text { get; private set; } = string.Empty;
    public int CaretIndex { get; set; }

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public void SetText(string? newText, bool recordUndo)
    {
        string normalized = (newText ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
        if (string.Equals(Text, normalized, StringComparison.Ordinal))
        {
            ClampCaret();
            return;
        }

        if (recordUndo)
        {
            PushUndo(Text);
            _redo.Clear();
        }

        Text = normalized;
        ClampCaret();
    }

    public void Clear()
    {
        if (Text.Length == 0) return;
        PushUndo(Text);
        _redo.Clear();
        Text = string.Empty;
        CaretIndex = 0;
    }

    public bool Undo()
    {
        if (_undo.Count == 0) return false;
        _redo.Push(Text);
        Text = _undo.Pop();
        ClampCaret();
        return true;
    }

    public bool Redo()
    {
        if (_redo.Count == 0) return false;
        _undo.Push(Text);
        Text = _redo.Pop();
        ClampCaret();
        return true;
    }

    public int CountLines()
    {
        if (Text.Length == 0) return 1;
        int lines = 1;
        for (int i = 0; i < Text.Length; i++)
        {
            if (Text[i] == '\n') lines++;
        }
        return lines;
    }

    public (int Line, int Column) GetLineAndColumn()
    {
        int idx = Math.Clamp(CaretIndex, 0, Text.Length);
        int line = 1;
        int lineStart = 0;

        for (int i = 0; i < idx; i++)
        {
            if (Text[i] == '\n')
            {
                line++;
                lineStart = i + 1;
            }
        }

        return (line, (idx - lineStart) + 1);
    }

    public CodeStats Analyze()
    {
        int lineCount = CountLines();
        int nonEmptyLines = 0;
        int charCount = Text.Length;
        int wordCount = 0;
        int todoCount = 0;
        int braceBalance = 0;

        string[] lines = Text.Split('\n');
        foreach (string line in lines)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                nonEmptyLines++;
            }

            bool inWord = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (ch == '{') braceBalance++;
                else if (ch == '}') braceBalance--;

                if (!char.IsWhiteSpace(ch))
                {
                    if (!inWord)
                    {
                        wordCount++;
                        inWord = true;
                    }
                }
                else
                {
                    inWord = false;
                }
            }

            if (line.Contains("TODO", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("FIXME", StringComparison.OrdinalIgnoreCase))
            {
                todoCount++;
            }
        }

        return new CodeStats(lineCount, nonEmptyLines, charCount, wordCount, todoCount, braceBalance);
    }

    public void TrimTrailingWhitespace()
    {
        string[] lines = Text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            lines[i] = lines[i].TrimEnd(' ', '\t');
        }
        SetText(string.Join("\n", lines), recordUndo: true);
    }

    public void ConvertTabsToSpaces(int spacesPerTab = 4)
    {
        int count = Math.Max(1, spacesPerTab);
        string replacement = new string(' ', count);
        SetText(Text.Replace("\t", replacement), recordUndo: true);
    }

    public void LoadFromFile(string path)
    {
        string content = File.ReadAllText(path, Encoding.UTF8);
        SetText(content, recordUndo: true);
        CaretIndex = 0;
    }

    public void SaveToFile(string path)
    {
        string crlf = Text.Replace("\n", "\r\n");
        File.WriteAllText(path, crlf, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private void PushUndo(string snapshot)
    {
        if (_undo.Count >= MaxUndoSteps)
        {
            var arr = _undo.ToArray();
            _undo.Clear();
            for (int i = arr.Length - 2; i >= 0; i--)
            {
                _undo.Push(arr[i]);
            }
        }
        _undo.Push(snapshot);
    }

    private void ClampCaret()
    {
        CaretIndex = Math.Clamp(CaretIndex, 0, Text.Length);
    }
}