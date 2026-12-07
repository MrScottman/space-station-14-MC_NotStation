using Content.Shared.CCVar;
using Robust.Client;
using Robust.Client.Graphics;
using Robust.Shared;
using Robust.Shared.Configuration;

namespace Content.Client.GameTicking.Managers;

public sealed partial class TitleWindowManager
{
    [Dependency] private IBaseClient _client = default!;
    [Dependency] private IClyde _clyde = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameController _gameController = default!;

    public void Initialize()
    {
        _cfg.OnValueChanged(CVars.GameHostName, _ => OnHostnameChange(), true);
        _cfg.OnValueChanged(CCVars.GameHostnameInTitlebar, _ => OnHostnameChange(), true);

        _client.RunLevelChanged += (_, _) => OnHostnameChange();
    }

    private void OnHostnameChange()
    {
        var defaultWindowTitle = "MC NotStation 14";

        if (_client.RunLevel != ClientRunLevel.InGame)
        {
            _clyde.SetWindowTitle(defaultWindowTitle);
            return;
        }

        _clyde.SetWindowTitle(
            _cfg.GetCVar(CCVars.GameHostnameInTitlebar)
                ? _cfg.GetCVar(CVars.GameHostName) + " - " + defaultWindowTitle
                : defaultWindowTitle);
    }
    // You thought I would remove the :3 from this code? You were wrong.
}
