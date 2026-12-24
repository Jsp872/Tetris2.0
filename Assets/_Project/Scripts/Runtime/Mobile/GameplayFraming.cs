using UnityEngine;
using UnityEngine.UIElements;

namespace Tetris {
    /// <summary>
    /// En portrait, cadre la caméra pour que le plateau remplisse l'emplacement "board-space" du HUD
    /// (entre les statistiques en haut et les boutons tactiles en bas). En paysage, la caméra de la scène est laissée telle quelle.
    /// Le plateau est dessiné dans le monde, pas dans l'interface : seule la caméra le fait coïncider avec la mise en page.
    /// Ajouté tout seul par le <see cref="HUD"/>.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [DefaultExecutionOrder(100)]
    public class GameplayFraming : MonoBehaviour {
        /// <summary>Marge autour du plateau, en cases (le cadre en verre dépasse un peu).</summary>
        const float Margin = 0.7f;

        UIDocument _document;
        Board _board;
        Camera _camera;
        VisualElement _boardSpace;
        Vector3 _landscapePosition;
        float _landscapeSize;
        bool _isFramed;

        void Awake() {
            _document = GetComponent<UIDocument>();
        }

        void LateUpdate() {
            if (_camera == null) {
                _camera = Camera.main;
                if (_camera == null) return;

                _landscapePosition = _camera.transform.position;
                _landscapeSize = _camera.orthographicSize;
            }

            if (!ResponsiveUi.IsPortrait) {
                if (_isFramed) RestoreLandscape();
                return;
            }

            if (_board == null) _board = FindAnyObjectByType<Board>();
            VisualElement root = _document.rootVisualElement;
            if (_boardSpace == null && root != null) _boardSpace = root.Q(className: "board-space");
            if (_board == null || _boardSpace == null) return;

            Frame(root);
        }

        void OnDisable() {
            if (_isFramed) RestoreLandscape();
        }

        void Frame(VisualElement root) {
            Rect panel = root.layout;
            Rect space = _boardSpace.worldBound;
            if (float.IsNaN(space.width) || space.width <= 0f || panel.width <= 0f || panel.height <= 0f) return;

            // Emplacement du plateau en fractions de l'écran (y vers le haut, comme le monde).
            Vector2 center = new Vector2(space.center.x / panel.width, 1f - space.center.y / panel.height);
            Vector2 fraction = new Vector2(space.width / panel.width, space.height / panel.height);

            // Pixels d'écran par unité du monde : le plateau tient en largeur et en hauteur.
            float pixelsPerUnit = Mathf.Min(
                fraction.x * Screen.width / (_board.Width + Margin),
                fraction.y * Screen.height / (_board.Height + Margin));
            if (pixelsPerUnit <= 0f) return;

            float size = Screen.height / (2f * pixelsPerUnit);
            Vector3 boardCenter = new Vector3((_board.Width - 1) * 0.5f, (_board.Height - 1) * 0.5f, _landscapePosition.z);
            Vector3 position = boardCenter;
            position.x -= (center.x - 0.5f) * Screen.width / pixelsPerUnit;
            position.y -= (center.y - 0.5f) * Screen.height / pixelsPerUnit;

            bool sizeChanged = !Mathf.Approximately(_camera.orthographicSize, size);
            _camera.orthographicSize = size;
            _camera.transform.position = position;
            _isFramed = true;

            // L'image de fond de la musique remplit la vue : elle suit le zoom.
            if (sizeChanged) LockerGameplay.Instance?.RefreshCover();
        }

        void RestoreLandscape() {
            _isFramed = false;
            if (_camera == null) return;

            _camera.orthographicSize = _landscapeSize;
            _camera.transform.position = _landscapePosition;
            LockerGameplay.Instance?.RefreshCover();
        }
    }
}
