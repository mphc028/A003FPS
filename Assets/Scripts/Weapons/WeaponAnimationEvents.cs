using UnityEngine;

/// <summary>
/// Receives animation events on the weapon's Animator object (added automatically).
/// In the Animation window (or the model's Import Settings > Animation > Events) add events with these function names:
///   PlayWeaponSound (String parameter = a sound key, e.g. "MagOut"): the clip(s) for that key are set in the
///                   WeaponData asset (Animation Sounds). Recommended: animations stay shared, sounds per weapon.
///   PlaySound       (Object parameter = an AudioClip): plays that exact clip.
///   ReleaseGrenade  (no parameter): the moment the grenade leaves the hand in GrenadeThrow.
///
/// Default keys installed on the demo weapons (Tools > FPS > Weapon Audio):
///   Draw, Holster, ReloadStart, MagOut, MagIn, BoltRelease, SlideRelease, Rattle.
/// </summary>
public class WeaponAnimationEvents : MonoBehaviour
{
    private WeaponViewModel viewModel;

    private void Awake() => viewModel = GetComponentInParent<WeaponViewModel>(true);

    public void PlayWeaponSound(string key)
    {
        if (viewModel != null && !string.IsNullOrEmpty(key)) viewModel.RaiseSoundCue(key);
    }

    public void PlaySound(Object clip)
    {
        if (viewModel != null && clip is AudioClip audioClip) viewModel.RaiseSound(audioClip);
    }

    public void ReleaseGrenade()
    {
        if (viewModel != null) viewModel.RaiseGrenadeRelease();
    }
}
