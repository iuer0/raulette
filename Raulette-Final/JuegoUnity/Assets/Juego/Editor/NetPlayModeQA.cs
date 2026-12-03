using Lacetania.Roulette;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Lacetania.Editor
{
    // PvP en red (Docs/PVP.md, paso 3): GameScreen real contra un rival simulado por TCP.
    // Unity -batchmode -projectPath . -executeMethod Lacetania.Editor.NetPlayModeQA.Run
    // (sin -quit: la prueba cierra el Editor con código 0 si pasa y 1 si falla).
    public static class NetPlayModeQA
    {
        [MenuItem("Lacetania/Probar partida en red (Play Mode)")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Juego/Scenes/Juego.unity");
            SessionState.SetBool(NetPlayModeProbe.Flag, true);
            EditorApplication.isPlaying = true;
        }

        // Paso 5: recorrido completo desde el menú real, como host y como cliente.
        [MenuItem("Lacetania/Probar menú de partida en red (Play Mode)")]
        public static void RunMenu()
        {
            EditorSceneManager.OpenScene("Assets/SemestreFinal/Scenes/MainMenu.unity");
            SessionState.SetBool(NetMenuProbe.Flag, true);
            EditorApplication.isPlaying = true;
        }

        // Paso 4: dos pantallas de selección de personaje conectadas por TCP.
        [MenuItem("Lacetania/Probar selección de personajes en red (Play Mode)")]
        public static void RunLobby()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            SessionState.SetBool(NetLobbyProbe.Flag, true);
            EditorApplication.isPlaying = true;
        }
    }
}
