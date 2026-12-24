using System;
using UnityEngine;
using UnityEngine.InputSystem;
using ScrapScrapAP.Archipelago;
using BAP.SCRAP;

namespace ScrapScrapAP.UI;

public class APMenu : MonoBehaviour
{
  private bool _isOpen;
  private bool _hasInputFocus;

  private void OnDisable()
  {
    SetMenuOpen(false);
  }

  public APMenu(IntPtr pointer)
      : base(pointer)
  {
  }

  private void SetMenuOpen(bool open)
  {
    if (_isOpen == open)
    {
      return;
    }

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

    Plugin.ModLog.LogInfo(
        $"AP Menu | Open: {_isOpen} | " +
        $"Mouse locked: {InputFocus.IsMouseLocked}"
    );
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

  private void OnGUI()
  {
    if (!_isOpen)
    {
      return;
    }

    const float width = 440f;
    const float height = 160f;

    float x = (Screen.width - width) / 2f;
    float y = (Screen.height - height) / 2f;

    GUI.Box(
        new Rect(x, y, width, height),
        "SCRAPSCRAP | Archipelago"
    );

    var session = APClient.Session;

    bool connected =
        session != null &&
        session.Socket.Connected;

    GUI.Label(
        new Rect(x + 20f, y + 35f, width - 40f, 25f),
        $"Connection: {(connected ? "Connected" : "Disconnected")}"
    );

    GUI.Label(
        new Rect(x + 20f, y + 60f, width - 40f, 25f),
        $"Configured save slot: {Plugin.APSaveSlot}"
    );

    GUI.Label(
        new Rect(x + 20f, y + 85f, width - 40f, 25f),
        $"Archipelago save: {(APSaveState.IsActive ? "Active" : "Inactive")}"
    );

    GUI.Label(
    new Rect(x + 20f, y + 120f, width - 155f, 25f),
    $"Press {Plugin.MenuKey.Value} to close"
);

    if (GUI.Button(
        new Rect(x + width - 105f, y + 120f, 85f, 25f),
        "Close"
    ))
    {
      SetMenuOpen(false);
    }
  }
}