using System;
using UnityEngine;

namespace ScrapScrapAP.UI;

public partial class APMenu
{
    private string _focusedField = "";
    private int _textCaret;
    private bool _selectAllText;
    private bool _clipboardErrorReported;

    private const int MaxFieldLength = 256;

    private void ClearConnectionTextFocus()
    {
        _focusedField = "";
        _textCaret = 0;
        _selectAllText = false;
    }

    // GUI.TextField is not usable in this game's IL2CPP build because
    // TextEditor.SaveBackup fails to unstrip. Render a button and handle key events.
    private string DrawEditableField(
            Rect rect,
            string fieldId,
            string value,
            bool masked
    )
    {
        bool focused =
                GUI.enabled &&
                _focusedField == fieldId;

        if (focused)
        {
            value = HandleFieldInput(value, Event.current);
        }

        focused =
                GUI.enabled &&
                _focusedField == fieldId;

        string display = masked
                ? new string('*', value.Length)
                : value;

        if (focused)
        {
            _textCaret = Math.Clamp(
                    _textCaret, 0, value.Length
            );

            display = _selectAllText
                    ? "[ " + display + " ]"
                    : display.Insert(_textCaret, "|");
        }

        if (display.Length == 0)
        {
            display = "Click to edit";
        }

        Color previousColor = GUI.backgroundColor;

        try
        {
            if (focused)
            {
                GUI.backgroundColor =
                        new Color(0.4f, 0.65f, 0.85f);
            }

            if (GUI.Button(rect, display))
            {
                _focusedField = fieldId;
                _textCaret = value.Length;
                _selectAllText = true;
            }
        }
        finally
        {
            GUI.backgroundColor = previousColor;
        }

        return value;
    }

    private string HandleFieldInput(string value, Event input)
    {
        if (input == null || input.type != EventType.KeyDown)
        {
            return value;
        }

        _textCaret = Math.Clamp(_textCaret, 0, value.Length);

        bool shortcut = input.control || input.command;

        if (shortcut)
        {
            if (input.keyCode == KeyCode.A)
            {
                _selectAllText = true;
            }
            else if (input.keyCode == KeyCode.V)
            {
                try
                {
                    string text = GUIUtility.systemCopyBuffer;

                    text = text.Replace("\r", "")
                                          .Replace("\n", "")
                                          .Replace("\t", "");

                    if (text.Length > 0)
                    {
                        value = InsertFieldText(value, text);
                    }
                }
                catch (Exception ex)
                {
                    if (!_clipboardErrorReported)
                    {
                        Plugin.ModLog.LogWarning(
                                $"Clipboard unavailable: {ex.Message}"
                        );

                        _clipboardErrorReported = true;
                    }
                }
            }

            input.Use();
            return value;
        }

        switch (input.keyCode)
        {
            case KeyCode.Backspace:
                if (_selectAllText)
                {
                    value = InsertFieldText(value, "");
                }
                else if (_textCaret > 0)
                {
                    value = value.Remove(_textCaret - 1, 1);
                    _textCaret--;
                }
                break;

            case KeyCode.Delete:
                if (_selectAllText)
                {
                    value = InsertFieldText(value, "");
                }
                else if (_textCaret < value.Length)
                {
                    value = value.Remove(_textCaret, 1);
                }
                break;

            case KeyCode.LeftArrow:
                _textCaret = _selectAllText
                        ? 0
                        : Math.Max(0, _textCaret - 1);

                _selectAllText = false;
                break;

            case KeyCode.RightArrow:
                _textCaret = _selectAllText
                        ? value.Length
                        : Math.Min(value.Length, _textCaret + 1);

                _selectAllText = false;
                break;

            case KeyCode.Home:
                _textCaret = 0;
                _selectAllText = false;
                break;

            case KeyCode.End:
                _textCaret = value.Length;
                _selectAllText = false;
                break;

            case KeyCode.Return:
            case KeyCode.KeypadEnter:
            case KeyCode.Escape:
            case KeyCode.Tab:
                ClearConnectionTextFocus();
                break;

            default:
                if (input.character == '\0' ||
                        char.IsControl(input.character))
                {
                    return value;
                }

                value = InsertFieldText(
                        value, input.character.ToString()
                );

                break;
        }

        input.Use();

        return value;
    }

    private string InsertFieldText(string value, string text)
    {
        if (_selectAllText)
        {
            value = "";
            _textCaret = 0;
            _selectAllText = false;
        }

        int available = Math.Max(
                0, MaxFieldLength - value.Length
        );

        if (text.Length > available)
        {
            text = text.Substring(0, available);
        }

        value = value.Insert(_textCaret, text);
        _textCaret += text.Length;

        return value;
    }
}
