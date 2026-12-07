using CodeBot.Core;
using CodeBot.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CodeBot.UI
{
    /// <summary>
    /// Scurtăturile de la tastatură din scena de joc (Input System).
    /// Sunt ignorate cât timp un panou modal este deschis, cu excepția tastei Esc.
    ///
    ///   1–7 / ↑ ← →   adaugă Înainte, Stânga, Dreapta, Salt, Interacțiune, Așteaptă, Repetă
    ///   8             Sfârșit repetare
    ///   Enter         Execută            Spațiu   Pauză / continuă
    ///   R             Oprește și resetează
    ///   Backspace     Șterge ultima      Delete   Șterge selecția
    ///   Tab           Viteză 1× / 2×     Esc      Meniu de pauză
    ///   Q / E         Rotește camera     F        Recentrează camera
    ///   H             Ajutor
    /// </summary>
    public class GameInput : MonoBehaviour
    {
        [SerializeField] private GameUI gameUI;
        [SerializeField] private CameraRig cameraRig;

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || gameUI == null) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                gameUI.HandleEscape();
                return;
            }
            if (OverlayPanel.AnyOpen) return;

            var ctrl = gameUI.Controller;
            var panel = gameUI.ProgramPanel;

            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) panel.AddCommand(CommandType.Forward);
            if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) panel.AddCommand(CommandType.TurnLeft);
            if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) panel.AddCommand(CommandType.TurnRight);
            if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) panel.AddCommand(CommandType.Jump);
            if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) panel.AddCommand(CommandType.Interact);
            if (kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame) panel.AddCommand(CommandType.Wait);
            if (kb.digit7Key.wasPressedThisFrame || kb.numpad7Key.wasPressedThisFrame) panel.AddCommand(CommandType.RepeatStart);
            if (kb.digit8Key.wasPressedThisFrame || kb.numpad8Key.wasPressedThisFrame) panel.AddCommand(CommandType.RepeatEnd);

            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) ctrl.Execute();
            if (kb.spaceKey.wasPressedThisFrame) ctrl.TogglePause();
            if (kb.rKey.wasPressedThisFrame) ctrl.StopAndReset();
            if (kb.backspaceKey.wasPressedThisFrame) panel.DeleteLast();
            if (kb.deleteKey.wasPressedThisFrame) panel.DeleteSelected();
            if (kb.tabKey.wasPressedThisFrame) panel.ToggleSpeed();
            if (kb.hKey.wasPressedThisFrame) gameUI.OpenHelp();
            if (kb.fKey.wasPressedThisFrame && cameraRig != null) cameraRig.ResetView();
        }
    }
}
