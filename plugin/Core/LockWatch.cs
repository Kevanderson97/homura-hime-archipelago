namespace HomuraHimeAP.Core;

/// <summary>
/// Decides when the player lock of the game (<c>InputHUDPermissionManager</c>) is held for good: the object that took it is switched
/// off, so nothing can ever release it. A quest round that the game switches off while its intro holds the lock (a save loaded
/// into a level whose round is already past) leaves the player frozen. A short wait first, because a holder can be off for a moment
/// while a scene is being set up.
/// </summary>
internal sealed class LockWatch
{
    private readonly int _graceFrames;
    private int _frames;

    internal LockWatch(int graceFrames) => _graceFrames = graceFrames;

    /// <summary>Call every frame. True once, after the lock has been held by something switched off for the grace period.</summary>
    internal bool ShouldRelease(bool lockHeld, bool holderSwitchedOff)
    {
        if (!lockHeld || !holderSwitchedOff)
        {
            _frames = 0;
            return false;
        }

        if (++_frames < _graceFrames) return false;
        _frames = 0;
        return true;
    }
}
