using UnityEngine;

namespace MythicalWars.Game
{
    // The clock of the interface shaders: unscaled time, so the pace of the battle and the pause do not change it.
    // Reduced motion is read every frame: the streak on the headings stops as soon as the setting is switched.
    internal sealed class UiClock : MonoBehaviour
    {
        private static readonly int TimeId = Shader.PropertyToID("_MwUiTime");
        private static readonly int ShineId = Shader.PropertyToID("_MwShine");

        public static void Create(GameObject host)
        {
            host.AddComponent<UiClock>().Update();
        }

        private void Update()
        {
            Shader.SetGlobalFloat(TimeId, Time.unscaledTime);
            Shader.SetGlobalFloat(ShineId, GameSettings.ReducedMotion ? 0 : 1);
        }

        private void OnDestroy()
        {
            Shader.SetGlobalFloat(ShineId, 0);
        }
    }
}
