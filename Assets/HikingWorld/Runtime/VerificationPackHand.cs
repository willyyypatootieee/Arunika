#if UNITY_EDITOR
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace HikingWorld.Editor
{
    // Editor-only simulated held select. Runtime transfer still requires real select input.
    public sealed class VerificationPackHand : XRDirectInteractor
    {
        public override bool isSelectActive => true;
    }
}
#endif
