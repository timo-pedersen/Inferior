using Inferior.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Inferior.Game.Mcp;

/// <summary>Game-thread-only developer communication panel. Never modifies simulation state.</summary>
internal sealed class McpOverlay(McpMessages messages)
{
    private KeyboardState _previousKeys;
    private bool _editing;
    private bool _waitForRelease;
    private string _draft = "";
    public bool IsCapturing => _editing || _waitForRelease;

    // Called with real input before the flight state processes any keyboard shortcuts.
    // True means consume the entire frame's flight input, including the closing key.
    public bool UpdateInput(KeyboardState keys, bool allowed)
    {
        bool Pressed(Keys key) => keys.IsKeyDown(key) && !_previousKeys.IsKeyDown(key);
        bool consume = _editing || _waitForRelease;
        if (_waitForRelease)
        {
            if (keys.GetPressedKeys().Length == 0) _waitForRelease = false;
        }
        else if (_editing)
        {
            if (!allowed || Pressed(Keys.Escape)) Close();
            else if (Pressed(Keys.Enter))
            {
                if (!string.IsNullOrWhiteSpace(_draft)) messages.PostPlayerMessage(_draft);
                Close();
            }
            else if (Pressed(Keys.Back) && _draft.Length > 0) _draft = _draft[..^1];
        }
        else if (allowed && Pressed(Keys.Enter) &&
            (keys.IsKeyDown(Keys.LeftControl) || keys.IsKeyDown(Keys.RightControl)))
        {
            _editing = true;
            _draft = "";
            consume = true;
        }
        _previousKeys = keys;
        return consume;
    }

    public bool TryType(char character)
    {
        if (!_editing) return false;
        if (!char.IsControl(character) && _draft.Length < McpMessages.MaxLength)
            _draft += character;
        return true;
    }

    public void Close()
    {
        _waitForRelease |= _editing;
        _draft = "";
        _editing = false;
    }

    public void Draw(SpriteBatch sb, SpriteFont font, Texture2D pixel, Viewport viewport,
        bool available, bool active)
    {
        int width = Math.Min(440, viewport.Width - 32);
        if (width < 180 || viewport.Height < 320) return;
        const float scale = .78f;
        int lineHeight = (int)Math.Ceiling(font.LineSpacing * scale) + 2;
        var view = messages.GetView();
        var accent = new Color(90, 200, 190);
        var dim = new Color(165, 185, 190);
        var lines = new List<(string Text, Color Color)>();
        lines.Add((active ? "MCP / PILOT INPUT ACTIVE" : available ? "MCP / READY" : "MCP / INPUT PAUSED", accent));
        if (view.AgentMessage is { } agent)
            AddWrapped("MCP: " + agent, Color.White);
        if (view.PlayerMessage is { } player)
            AddWrapped("YOU: " + player.Text, dim);
        AddWrapped(_editing ? "> " + _draft + "_" : "Ctrl+Enter: message pilot", _editing ? Color.White : dim);
        if (_editing) lines.Add(("Enter: send   Esc: cancel", accent));

        // Keep the panel clear of the main reticle and cockpit rail on small viewports.
        int maxLines = Math.Max(2, (viewport.Height / 2 - 24) / lineHeight);
        if (lines.Count > maxLines)
        {
            // Preserve header and the newest lines (including composer controls).
            lines.RemoveRange(1, lines.Count - maxLines);
        }
        int height = 16 + lines.Count * lineHeight;
        int x = viewport.Width - width - 16, y = 16;
        sb.Draw(pixel, new Rectangle(x, y, width, height), new Color(8, 15, 20, 230));
        sb.Draw(pixel, new Rectangle(x, y, 2, height), accent);
        for (int i = 0; i < lines.Count; i++)
            FontHelper.Draw(sb, font, lines[i].Text, new Vector2(x + 10, y + 8 + i * lineHeight), lines[i].Color, scale);

        void AddWrapped(string text, Color color)
        {
            // Word wrapping, including long unbroken words. Sanitize before measuring.
            string remaining = FontHelper.Sanitize(font, text);
            while (remaining.Length > 0)
            {
                // Binary search for a fitting prefix instead of measuring every
                // possible suffix length each rendered frame.
                int low = 1, high = remaining.Length;
                while (low < high)
                {
                    int mid = (low + high + 1) / 2;
                    if (font.MeasureString(remaining[..mid]).X * scale <= width - 20) low = mid;
                    else high = mid - 1;
                }
                int count = low;
                if (count < remaining.Length)
                {
                    int space = remaining.LastIndexOf(' ', count - 1, count);
                    if (space > 0) count = space;
                }
                lines.Add((remaining[..count], color));
                remaining = remaining[count..].TrimStart();
            }
        }
    }
}
