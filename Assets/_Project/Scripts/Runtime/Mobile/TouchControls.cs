using System;
using Tetris.Events;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tetris {
    /// <summary>
    /// Boutons tactiles du HUD (bloc "touch-controls" de HUD.uxml, visible seulement sur un appareil tactile).
    /// Publie les mêmes événements que <see cref="InputReader"/> : le gameplay ne sait pas d'où vient l'input.
    /// Gauche et droite se maintiennent (répétition gérée par <see cref="GameManager"/>), descendre aussi,
    /// tourner et pause se déclenchent à l'appui. Chaque bouton suit son propre doigt, donc plusieurs boutons
    /// peuvent être tenus en même temps.
    /// Ajouté tout seul par le <see cref="HUD"/>.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class TouchControls : MonoBehaviour {
        const string PressedClass = "touch-button--pressed";
        const int NoPointer = -1;

        bool _isBound;
        bool _isLeftHeld;
        bool _isRightHeld;
        bool _isDownHeld;
        int _moveDirection;

        void Update() {
            if (!_isBound) TryBind();
        }

        void OnDisable() {
            // Évite un input resté "maintenu" si le HUD disparaît pendant un appui.
            bool wasDownHeld = _isDownHeld;
            _isLeftHeld = false;
            _isRightHeld = false;
            _isDownHeld = false;
            PublishMove();
            if (wasDownHeld) PublishDown(false);
        }

        void TryBind() {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            VisualElement left = root?.Q("touch-left");
            if (left == null) return;

            _isBound = true;
            BindHold(left, held => {
                _isLeftHeld = held;
                PublishMove();
            });
            BindHold(root.Q("touch-right"), held => {
                _isRightHeld = held;
                PublishMove();
            });
            BindHold(root.Q("touch-down"), held => {
                _isDownHeld = held;
                PublishDown(held);
            });
            BindHold(root.Q("touch-rotate"), held => {
                if (held) EventBus<RotateInputEvent>.Publish(new RotateInputEvent());
            });
            BindHold(root.Q("touch-pause"), held => {
                if (held) EventBus<PauseInputEvent>.Publish(new PauseInputEvent());
            });
        }

        void PublishMove() {
            int direction = (_isRightHeld ? 1 : 0) - (_isLeftHeld ? 1 : 0);
            if (direction == _moveDirection) return;

            _moveDirection = direction;
            EventBus<MoveInputEvent>.Publish(new MoveInputEvent(direction));
        }

        static void PublishDown(bool isPressed) {
            EventBus<DownInputEvent>.Publish(new DownInputEvent(isPressed));
        }

        /// <summary>
        /// <paramref name="onChanged"/> reçoit true à l'appui et false au relâchement.
        /// Le doigt est "capturé" : le relâchement arrive même s'il a glissé hors du bouton.
        /// </summary>
        static void BindHold(VisualElement button, Action<bool> onChanged) {
            if (button == null) return;

            int pointer = NoPointer;

            void Release() {
                if (pointer == NoPointer) return;

                int id = pointer;
                pointer = NoPointer;
                button.RemoveFromClassList(PressedClass);
                if (button.HasPointerCapture(id)) button.ReleasePointer(id);
                onChanged(false);
            }

            button.RegisterCallback<PointerDownEvent>(e => {
                if (pointer != NoPointer) return;

                pointer = e.pointerId;
                button.CapturePointer(e.pointerId);
                button.AddToClassList(PressedClass);
                onChanged(true);
                e.StopPropagation();
            });
            button.RegisterCallback<PointerUpEvent>(e => {
                if (e.pointerId == pointer) Release();
            });
            button.RegisterCallback<PointerCancelEvent>(e => {
                if (e.pointerId == pointer) Release();
            });
            button.RegisterCallback<PointerCaptureOutEvent>(e => {
                if (e.pointerId == pointer) Release();
            });
        }
    }
}
