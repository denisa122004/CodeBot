using UnityEngine;
using UnityEngine.SceneManagement;

namespace CodeBot.Game
{
    /// <summary>
    /// Navigarea între scene. Fiecare nivel se încarcă prin reîncărcarea scenei „Game”,
    /// astfel încât obiectele și corutinele nivelului anterior sunt distruse automat.
    /// </summary>
    public static class GameSession
    {
        public const string MenuScene = "MainMenu";
        public const string GameScene = "Game";

        /// <summary>Nivelul care trebuie încărcat de scena Game (index de la 0).</summary>
        public static int CurrentLevelIndex { get; private set; }

        /// <summary>Panoul pe care meniul îl deschide la întoarcere (ex. selectarea nivelurilor după final).</summary>
        public static string MenuPanelOnReturn;

        public static void PlayLevel(int index)
        {
            CurrentLevelIndex = Mathf.Clamp(index, 0, SaveSystem.LevelCount - 1);
            SaveSystem.SetLastPlayed(CurrentLevelIndex);
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameScene);
        }

        /// <summary>Folosit de teste/scena Game pornită direct din editor.</summary>
        public static void SetLevelWithoutLoading(int index) => CurrentLevelIndex = Mathf.Clamp(index, 0, SaveSystem.LevelCount - 1);

        public static void ReturnToMenu(string panel = null)
        {
            MenuPanelOnReturn = panel;
            Time.timeScale = 1f;
            SceneManager.LoadScene(MenuScene);
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Butonul Ieșire are sens doar în buildul desktop.</summary>
        public static bool CanQuit => Application.platform != RuntimePlatform.WebGLPlayer;
    }
}
