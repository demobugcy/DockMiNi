using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DockMini.Helpers;

namespace DockMini.Modules;

public class NovelReader
{
    private readonly TextBlock _displayTextBlock;
    private readonly List<string> _lines = new();
    private int _currentLineIndex;
    private int _displayLineCount = 3;

    public string? FilePath { get; private set; }
    public int TotalLines => _lines.Count;
    public int CurrentLine => _currentLineIndex + 1;

    public bool IsAtTop => _lines.Count == 0 || _currentLineIndex == 0;
    public bool IsAtBottom => _lines.Count == 0 || _currentLineIndex >= _lines.Count - 1;

    public int DisplayLineCount
    {
        get => _displayLineCount;
        set
        {
            _displayLineCount = Math.Clamp(value, 1, 20);
            UpdateDisplay();
        }
    }

    public NovelReader(TextBlock displayTextBlock)
    {
        _displayTextBlock = displayTextBlock;
    }

    public bool LoadFile(string filePath, bool resumeFromLastPosition = true)
    {
        try
        {
            if (!File.Exists(filePath)) return false;

            SaveCurrentProgress();

            _lines.Clear();
            _currentLineIndex = 0;

            string content = File.ReadAllText(filePath, Encoding.UTF8);
            var rawLines = content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var line in rawLines)
            {
                string trimmed = line.Trim();
                if (!string.IsNullOrEmpty(trimmed))
                {
                    _lines.Add(trimmed);
                }
            }

            FilePath = filePath;

            if (resumeFromLastPosition && _lines.Count > 0)
            {
                int savedLine = BookProgressManager.GetProgress(filePath);
                if (savedLine > 0 && savedLine < _lines.Count)
                {
                    _currentLineIndex = savedLine;
                }
            }

            UpdateDisplay();
            return true;
        }
        catch
        {
            return false;
        }
    }

    public void SaveCurrentProgress()
    {
        if (!string.IsNullOrEmpty(FilePath) && _lines.Count > 0)
        {
            BookProgressManager.SaveProgress(FilePath, _currentLineIndex);
        }
    }

    public void NextLine()
    {
        if (_lines.Count == 0) return;
        if (_currentLineIndex < _lines.Count - 1)
        {
            _currentLineIndex++;
            UpdateDisplay();
        }
    }

    public void PrevLine()
    {
        if (_lines.Count == 0) return;
        if (_currentLineIndex > 0)
        {
            _currentLineIndex--;
            UpdateDisplay();
        }
    }

    public void ScrollDown(int lines = 1)
    {
        if (_lines.Count == 0) return;
        _currentLineIndex = Math.Min(_currentLineIndex + lines, _lines.Count - 1);
        UpdateDisplay();
    }

    public void ScrollUp(int lines = 1)
    {
        if (_lines.Count == 0) return;
        _currentLineIndex = Math.Max(_currentLineIndex - lines, 0);
        UpdateDisplay();
    }

    public void JumpTo(int lineNumber)
    {
        if (_lines.Count == 0) return;
        _currentLineIndex = Math.Clamp(lineNumber - 1, 0, _lines.Count - 1);
        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        if (_displayTextBlock == null) return;

        if (_lines.Count == 0)
        {
            _displayTextBlock.Text = "未加载小说";
            return;
        }

        if (_displayLineCount <= 1)
        {
            _displayTextBlock.Text = _lines[_currentLineIndex];
        }
        else
        {
            var sb = new StringBuilder();
            for (int i = 0; i < _displayLineCount; i++)
            {
                int idx = _currentLineIndex + i;
                if (idx >= _lines.Count) break;
                if (i > 0) sb.Append('\n');
                sb.Append(_lines[idx]);
            }
            _displayTextBlock.Text = sb.ToString();
        }
    }
}
