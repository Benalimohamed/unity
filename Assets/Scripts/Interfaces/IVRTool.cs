using UnityEngine;

namespace FarmVR.Core
{
    /// <summary>
    /// Interface standardisée pour la manipulation d'outils en VR.
    /// Indépendant du framework VR utilisé (XRI, Oculus SDK, etc.).
    /// </summary>
    public interface IVRTool
    {
        bool IsHeld { get; }
        Transform ToolTransform { get; }

        void OnGrabbed(Transform interactor);
        void OnReleased();
        void OnActivateTool();
        void OnDeactivateTool();
    }
}
