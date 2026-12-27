using System.Linq;
using UnityEngine;
using ScrapScrapAP.Archipelago;

namespace ScrapScrapAP.UI;

public partial class APMenu
{
    private APMenuTab _selectedTab = APMenuTab.Connection;

    // The remaining enum entries are reserved for the post-Alpha tracker tabs.
    private static readonly APMenuTab[] Tabs =
    {
        APMenuTab.Connection,
        APMenuTab.Overview
    };

    private GUIStyle _titleStyle = null!;
    private GUIStyle _headingStyle = null!;
    private GUIStyle _textStyle = null!;
    private GUIStyle _noticeStyle = null!;

    private void OnGUI()
    {
        if (!_isOpen)
        {
            return;
        }

        EnsureStyles();

        // Use logical 1280x720 coordinates, including on larger displays.
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);

        if (scale <= 0f)
        {
            return;
        }

        var previousMatrix = GUI.matrix;

        try
        {
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            DrawMenu(Screen.width / scale, Screen.height / scale);
        }
        finally
        {
            // IMGUI state is global: always restore it after drawing our menu.
            GUI.matrix = previousMatrix;
        }
    }

    private void EnsureStyles()
    {
        if (_titleStyle != null)
        {
            return;
        }

        _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 22 };
        _headingStyle = new GUIStyle(GUI.skin.label) { fontSize = 18 };
        _textStyle = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        _noticeStyle = new GUIStyle(_textStyle) { wordWrap = true };
    }

    private static void DrawPanel(Rect rect, Color color)
    {
        Color previousColor = GUI.color;

        try
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }
        finally
        {
            GUI.color = previousColor;
        }
    }

    private void DrawMenu(float screenWidth, float screenHeight)
    {
        const float width = 920f;
        const float height = 560f;
        const float sidebarWidth = 180f;

        float x = (screenWidth - width) / 2f;
        float y = (screenHeight - height) / 2f;

        DrawPanel(new Rect(x, y, width, height), new Color(0.08f, 0.10f, 0.12f, 0.98f));

        GUI.Label(
            new Rect(x + 20f, y + 10f, width - 150f, 40f),
            "SCRAPSCRAP | Archipelago", _titleStyle);

        if (GUI.Button(new Rect(x + width - 100f, y + 15f, 80f, 30f), "Close"))
        {
            SetMenuOpen(false);
            return;
        }

        Rect sidebar = new Rect(x + 15f, y + 65f, sidebarWidth, height - 110f);
        Rect content = new Rect(
            x + sidebarWidth + 30f, y + 65f,
            width - sidebarWidth - 45f, height - 110f);

        DrawSidebar(sidebar);
        DrawTabContent(content);

        GUI.Label(
            new Rect(x + 20f, y + height - 35f, width - 40f, 25f),
            $"Press {Plugin.MenuKey.Value} to close", _textStyle);
    }

    private void DrawSidebar(Rect rect)
    {
        DrawPanel(rect, new Color(0.13f, 0.15f, 0.17f));

        for (int i = 0; i < Tabs.Length; i++)
        {
            APMenuTab tab = Tabs[i];
            bool selected = _selectedTab == tab;
            string label = GetTabName(tab);

            // Text indicator as well as colour, so selection is never colour-only.
            if (selected)
            {
                label = "> " + label;
            }

            Color previousColor = GUI.backgroundColor;

            try
            {
                if (selected)
                {
                    GUI.backgroundColor = new Color(0.4f, 0.65f, 0.85f);
                }

                if (GUI.Button(
                    new Rect(rect.x + 10f, rect.y + 10f + i * 42f, rect.width - 20f, 34f),
                    label))
                {
                    _selectedTab = tab;
                    ClearConnectionTextFocus();
                }
            }
            finally
            {
                GUI.backgroundColor = previousColor;
            }
        }
    }

    private static string GetTabName(APMenuTab tab)
    {
        return tab == APMenuTab.ReceivedItems ? "Received Items" : tab.ToString();
    }

    private void DrawTabContent(Rect rect)
    {
        DrawPanel(rect, new Color(0.16f, 0.18f, 0.20f));

        GUI.Label(
            new Rect(rect.x + 15f, rect.y + 10f, rect.width - 30f, 30f),
            GetTabName(_selectedTab), _headingStyle);

        switch (_selectedTab)
        {
            case APMenuTab.Connection:
                DrawConnection(rect);
                break;
            case APMenuTab.Overview:
                DrawOverview(rect);
                break;
            default:
                break;
        }
    }

    private void DrawOverview(Rect rect)
    {
        var session = APClient.Session;
        bool connected = session != null && session.Socket.Connected;

        DrawOverviewRow(rect, 55f, "Connection", connected ? "Connected" : "Disconnected");
        DrawOverviewRow(rect, 85f, "Configured save slot", Plugin.APSaveSlot.ToString());
        DrawOverviewRow(rect, 115f, "Archipelago save", APSaveState.IsActive ? "Active" : "Inactive");

        if (!connected)
        {
            return;
        }

        DrawOverviewRow(
            rect, 160f, "Locations checked",
            $"{session.Locations.AllLocationsChecked.Count()} / {session.Locations.AllLocations.Count()}");

        DrawOverviewRow(rect, 190f, "Total items received", session.Items.AllItemsReceived.Count().ToString());
    }

    private void DrawOverviewRow(Rect rect, float offset, string label, string value)
    {
        GUI.Label(
            new Rect(rect.x + 15f, rect.y + offset, 230f, 25f), label, _textStyle);

        GUI.Label(
            new Rect(rect.x + 250f, rect.y + offset, rect.width - 265f, 25f), value, _textStyle);
    }
}
