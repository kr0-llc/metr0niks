using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Runtime.Feel
{
    // Optional source of real clips: when TryGet returns a clip for an Sfx, HlAudio plays it instead of the synthesised one.
    public interface IClipBank { bool TryGet(Sfx sfx, out AudioClip clip); }
}
