using BAP.SCRAP;
using UnityEngine;
using ScrapScrapAP.Archipelago;

namespace ScrapScrapAP.UI;

public partial class APMenu
{
    private bool _connectionDraftLoaded;

    private string _draftServer = "";
    private string _draftPlayer = "";
    private string _draftPassword = "";
    private string _draftSaveSlot = "";

    private bool _draftAutoConnect;

    private void LoadConnectionDraft()
    {
        _draftServer = Plugin.ServerSetting.Value;
        _draftPlayer = Plugin.PlayerSetting.Value;
        _draftPassword = Plugin.PasswordSetting.Value;
        _draftSaveSlot = Plugin.SaveSlotSetting.Value.ToString();
        _draftAutoConnect = Plugin.AutoConnectSetting.Value;

        _connectionDraftLoaded = true;

        ClearConnectionTextFocus();
    }

    private void ConnectUsingDraft(
        bool replaceBinding = false)
    {
        if (!int.TryParse(
            _draftSaveSlot, out int saveSlot))
        {
            saveSlot = 0;
        }

        ClearConnectionTextFocus();

        APClient.BeginConnect(
            _draftServer.Trim(),
            Plugin.GameSetting.Value,
            _draftPlayer.Trim(),
            _draftPassword,
            saveSlot,
            _draftAutoConnect,
            replaceBinding
        );
    }

    private void DrawConnection(Rect rect)
    {
        if (!_connectionDraftLoaded)
        {
            LoadConnectionDraft();
        }

        var session = APClient.Session;

        bool connected =
            session != null &&
            session.Socket.Connected;

        bool canEdit =
            MainMenu.IsShowingMenu &&
            !GameSave.IsRestoring;

        string status = APClient.IsDisconnecting
    ? "Disconnecting..."
    : APClient.IsConnecting
        ? "Connecting..."
        : connected
            ? "Connected"
            : "Disconnected";

        GUI.Label(
            new Rect(
                rect.x + 15f,
                rect.y + 45f,
                rect.width - 30f,
                30f
            ),
            $"Status: {status}",
            _textStyle
        );

        bool previousEnabled = GUI.enabled;

        try
        {
            GUI.enabled =
    previousEnabled &&
    canEdit &&
    !APClient.IsConnecting &&
    !APClient.IsDisconnecting;

            _draftServer = DrawConnectionField(
                rect, 85f, "Server address", _draftServer
            );

            _draftPlayer = DrawConnectionField(
                rect, 120f, "AP player name", _draftPlayer
            );

            _draftPassword = DrawConnectionField(
                rect, 155f, "Password", _draftPassword, true
            );

            _draftSaveSlot = DrawConnectionField(
                rect, 190f, "SCRAPSCRAP save slot", _draftSaveSlot
            );

            _draftAutoConnect = GUI.Toggle(
                new Rect(
                    rect.x + 15f,
                    rect.y + 235f,
                    rect.width - 30f,
                    30f
                ),
                _draftAutoConnect,
                "Connect automatically on launch"
            );

            if (GUI.Button(
                new Rect(
                    rect.x + 15f,
                    rect.y + 285f,
                    140f,
                    32f
                ),
                "Reset changes"
            ))

            {
                LoadConnectionDraft();
            }
        }

        finally
        {
            GUI.enabled = previousEnabled;
        }
        bool previousConnectEnabled = GUI.enabled;

        try
        {
            GUI.enabled =
                previousConnectEnabled &&
                canEdit &&
                !APClient.IsConnecting &&
                !APClient.IsDisconnecting;
            string connectionButtonText = session == null
    ? "Connect"
    : "Disconnect";

            if (GUI.Button(
                new Rect(
                    rect.x + 165,
                    rect.y + 285,
                    120,
                    35
                ),
                connectionButtonText))
            {
                ClearConnectionTextFocus();

                if (session == null)
                {
                    ConnectUsingDraft();
                }
                else
                {
                    APClient.BeginDisconnect();
                }
            }
            if (session == null &&
    int.TryParse(_draftSaveSlot, out int requestedSlot) &&
    requestedSlot > 0 &&
    APClient.ReplacementRequiredSlot == requestedSlot)
            {
                if (GUI.Button(
                    new Rect(
                        rect.x + 295f,
                        rect.y + 285f,
                        215f,
                        35f
                    ),
                    $"Replace AP binding ({requestedSlot})"))
                {
                    ConnectUsingDraft(true);
                }
            }
        }
        finally
        {
            GUI.enabled = previousConnectEnabled;
        }

        string notice =
    !canEdit
        ? "Return to the main menu to change connection details."
        : APClient.IsConnecting
            ? "Connecting to Archipelago..."
            : APClient.LastConnectionError.Length > 0
                ? APClient.LastConnectionError
                : "Connection settings are saved after a successful login.";

        GUI.Label(
            new Rect(
                rect.x + 15f,
                rect.y + 335f,
                rect.width - 30f,
                30f
            ),
            notice,
            _textStyle
        );
    }

    private string DrawConnectionField(
        Rect rect,
        float offset,
        string label,
        string value,
        bool masked = false
    )
    {
        GUI.Label(
            new Rect(
                rect.x + 15f,
                rect.y + offset,
                180f,
                28f
            ),
            label,
            _textStyle
        );

        Rect field = new Rect(
            rect.x + 200f,
            rect.y + offset,
            rect.width - 215f,
            28f
        );

        return DrawEditableField(
            field,
            label,
            value,
            masked
        );
    }
}