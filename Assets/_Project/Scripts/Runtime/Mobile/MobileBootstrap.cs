using UnityEngine;

namespace Tetris {
    /// <summary>
    /// Réglages propres aux téléphones, appliqués une fois au lancement : portrait uniquement,
    /// écran toujours allumé, 60 images par seconde (Android plafonne à 30 sans cela).
    /// </summary>
    public static class MobileBootstrap {
        const int TargetFrameRate = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Apply() {
            if (!Application.isMobilePlatform) return;

            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = true;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
            Screen.orientation = ScreenOrientation.AutoRotation;

            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // L'option VSync n'existe pas sur mobile : sans elle, targetFrameRate est respecté.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFrameRate;
        }
    }
}
