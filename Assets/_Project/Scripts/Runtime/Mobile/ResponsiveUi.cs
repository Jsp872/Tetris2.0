using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tetris {
    /// <summary>
    /// Adapte l'interface au format de l'écran. Créé tout seul au lancement, il persiste entre les scènes.
    /// <list type="bullet">
    /// <item>Classe "portrait" sur la racine de chaque UIDocument quand l'écran est plus haut que large : Portrait.uss reprend les mises en page.</item>
    /// <item>Classe "touch" sur un appareil tactile : affiche les boutons tactiles du HUD (<see cref="TouchControls"/>).</item>
    /// <item>En portrait, la largeur de l'interface vaut <see cref="PortraitWidth"/> pixels (un téléphone de 1080 px de large ×2),
    /// pour que les textes restent lisibles ; en paysage, les réglages du PanelSettings sont ceux de l'asset.</item>
    /// <item>Marges de la zone sûre (encoche, barre de gestes) sur un appareil tactile.</item>
    /// </list>
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class ResponsiveUi : MonoBehaviour {
        public const string PortraitClass = "portrait";
        public const string TouchClass = "touch";

        /// <summary>Largeur logique de l'interface en portrait (la hauteur s'adapte à l'écran).</summary>
        public const int PortraitWidth = 540;

        const float ScanInterval = 0.5f;

        struct PanelDefaults {
            public PanelScaleMode ScaleMode;
            public Vector2Int Reference;
            public PanelScreenMatchMode MatchMode;
            public float Match;
        }

        static ResponsiveUi _instance;

        readonly Dictionary<PanelSettings, PanelDefaults> _defaults = new();
        Vector2Int _screenSize;
        float _nextScan;
        bool _isDirty = true;

        /// <summary>L'écran est plus haut que large (téléphone en portrait, ou fenêtre étroite).</summary>
        public static bool IsPortrait => Screen.height > Screen.width;

        /// <summary>
        /// Téléphone ou tablette. Dans l'éditeur, un Game view en portrait compte aussi (pratique pour tester sans Device Simulator).
        /// </summary>
        public static bool IsTouchDevice => UnityEngine.Device.Application.isMobilePlatform || (Application.isEditor && IsPortrait);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() {
            if (_instance != null) return;

            var go = new GameObject("Responsive UI");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<ResponsiveUi>();
        }

        void OnEnable() {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDisable() {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        void OnDestroy() {
            // Les PanelSettings sont des assets : en éditeur, on leur rend leurs valeurs pour ne rien modifier dans le projet.
            foreach (KeyValuePair<PanelSettings, PanelDefaults> pair in _defaults) {
                if (pair.Key != null) Restore(pair.Key, pair.Value);
            }
        }

        void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode) {
            _isDirty = true;
        }

        void Update() {
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size != _screenSize) {
                _screenSize = size;
                _isDirty = true;
            }

            // Un UIDocument peut apparaître ou reconstruire son arbre à tout moment : on revérifie régulièrement.
            if (!_isDirty && Time.unscaledTime < _nextScan) return;

            _nextScan = Time.unscaledTime + ScanInterval;
            _isDirty = false;
            Apply();
        }

        void Apply() {
            bool isPortrait = IsPortrait;
            bool isTouch = IsTouchDevice;

            foreach (UIDocument document in FindObjectsByType<UIDocument>()) {
                VisualElement root = document.rootVisualElement;
                if (root == null) continue;

                ApplyPanelSettings(document.panelSettings, isPortrait);
                root.EnableInClassList(PortraitClass, isPortrait);
                root.EnableInClassList(TouchClass, isTouch);
                if (isTouch) ApplySafeArea(root);
            }
        }

        void ApplyPanelSettings(PanelSettings settings, bool isPortrait) {
            if (settings == null) return;

            if (!_defaults.TryGetValue(settings, out PanelDefaults defaults)) {
                defaults = new PanelDefaults {
                    ScaleMode = settings.scaleMode,
                    Reference = settings.referenceResolution,
                    MatchMode = settings.screenMatchMode,
                    Match = settings.match,
                };
                _defaults[settings] = defaults;
            }

            if (!isPortrait) {
                Restore(settings, defaults);
                return;
            }

            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(PortraitWidth, PortraitWidth * 2);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0f;
        }

        static void Restore(PanelSettings settings, PanelDefaults defaults) {
            settings.scaleMode = defaults.ScaleMode;
            settings.referenceResolution = defaults.Reference;
            settings.screenMatchMode = defaults.MatchMode;
            settings.match = defaults.Match;
        }

        /// <summary>Marges en pixels d'interface (la zone sûre est donnée en pixels d'écran).</summary>
        void ApplySafeArea(VisualElement root) {
            float panelWidth = root.layout.width;
            if (float.IsNaN(panelWidth) || panelWidth <= 0f) {
                _isDirty = true; // Mise en page pas encore calculée.
                return;
            }

            float scale = panelWidth / Screen.width;
            Rect safe = Screen.safeArea;
            root.style.paddingLeft = safe.xMin * scale;
            root.style.paddingRight = (Screen.width - safe.xMax) * scale;
            root.style.paddingTop = (Screen.height - safe.yMax) * scale;
            root.style.paddingBottom = safe.yMin * scale;
        }
    }
}
