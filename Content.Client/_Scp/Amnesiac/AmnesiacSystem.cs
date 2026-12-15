using System.Collections.Generic;
using Content.Shared._Scp.Amnesiac;
using Robust.Client.UserInterface;
using Robust.Shared.Prototypes;

namespace Content.Client._Scp.Amnesiac;

public sealed partial class AmnesiacSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _prototype = default!;
    [Dependency] private IUserInterfaceManager _ui = default!;

    private readonly Queue<AmnesiacInfoEvent> _queue = new();
    private AmnesiacInfoWindow? _window;
    private AmnesiacInfoEvent? _currentEvent;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeNetworkEvent<AmnesiacInfoEvent>(OnInfo);
    }

    public override void Shutdown()
    {
        base.Shutdown();

        _queue.Clear();
        _currentEvent = null;
        CloseWindow();
    }

    private void OnInfo(AmnesiacInfoEvent ev)
    {
        _queue.Enqueue(ev);

        if (_currentEvent == null)
            ShowNext();
    }

    private void ShowNext()
    {
        if (!_queue.TryDequeue(out var ev))
        {
            _currentEvent = null;
            CloseWindow();
            return;
        }

        _currentEvent = ev;
        var reagent = _prototype.Index(ev.Reagent);

        if (_window is null or { Disposed: true })
        {
            _window = _ui.CreateWindow<AmnesiacInfoWindow>();
            _window.OnConfirmed += HandleConfirmed;
            _window.OnClose += HandleClosed;
        }

        _window.SetInfo(reagent.LocalizedName, Loc.GetString(ev.ErasedMemory), ev.ConfirmDelay);

        if (!_window.IsOpen)
            _window.OpenCentered();
    }

    private void HandleConfirmed()
    {
        if (_currentEvent is { } current)
            RaiseNetworkEvent(new AmnesiacConfirmEvent(current.Effect));

        _currentEvent = null;
        ShowNext();
    }

    private void HandleClosed()
    {
        if (_currentEvent == null)
            return;

        _currentEvent = null;
        ShowNext();
    }

    private void CloseWindow()
    {
        if (_window is { Disposed: false })
        {
            _window.OnConfirmed -= HandleConfirmed;
            _window.OnClose -= HandleClosed;
            _window.Close();
        }

        _window = null;
    }
}
