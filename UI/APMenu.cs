using System;
using BAP.SCRAP;
using UnityEngine;
using UnityEngine.InputSystem;
using ScrapScrapAP.Patches;

namespace ScrapScrapAP.UI;

public partial class APMenu : MonoBehaviour
{
    private bool _isOpen;
    private bool _hasInputFocus;

    private static bool _blockNativeUi;
    private static bool _waitForMouseRelease;
    private static int _blockThroughFrame = -1;

    internal static bool IsOpen => _blockNativeUi;

    public APMenu(IntPtr pointer) : base(pointer)
    {
    }

    private void OnDisable()
    {
        SetMenuOpen(false);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;

        if (keyboard == null)
        {
            return;
        }

        var key = keyboard[Plugin.MenuKey.Value];

        if (key != null && key.wasPressedThisFrame)
        {
            SetMenuOpen(!_isOpen);
        }
    }

    private void SetMenuOpen(bool open)
    {
        if (_isOpen == open)
        {
            return;
        }

        // The game's input focus stack handles cursor and native gameplay input.
        if (open)
        {
            InputFocus.Push(this);
            _hasInputFocus = true;
        }
        else if (_hasInputFocus)
        {
            InputFocus.Pop(this);
            _hasInputFocus = false;
        }

        _isOpen = open;
        _blockNativeUi = open;
        _waitForMouseRelease = !open;

        if (!open)
        {
            APMenuPausePatch.ReleasePause();
            ClearConnectionTextFocus();
        }
    }

    // Keep native UI raycasts blocked through mouse-up and one extra frame,
    // so clicking Close cannot activate a native control underneath.
    internal static bool BlocksNativePointerInput
    {
        get
        {
            if (_blockNativeUi)
            {
                return true;
            }

            if (_waitForMouseRelease)
            {
                var mouse = Mouse.current;

                if (mouse != null &&
                    (mouse.leftButton.isPressed ||
                     mouse.rightButton.isPressed ||
                     mouse.middleButton.isPressed))
                {
                    return true;
                }

                _waitForMouseRelease = false;
                _blockThroughFrame = Time.frameCount + 1;
            }

            return Time.frameCount <= _blockThroughFrame;
        }
    }
}
