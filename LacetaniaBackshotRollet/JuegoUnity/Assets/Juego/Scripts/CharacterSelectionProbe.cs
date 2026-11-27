#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using SemestreFinal.Menu;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lacetania.Roulette
{
    public sealed class CharacterSelectionProbe : MonoBehaviour
    {
        private static readonly string Folder = Path.GetFullPath("../CapturasQA/SeleccionPersonajes");
        private void OnEnable()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += OnLog;
        }
        private void OnDisable() => Application.logMessageReceived -= OnLog;
        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            { Debug.Log("[SelectionQA] FAILED " + message); EditorApplication.Exit(1); }
        }
        private static void Check(bool condition, string message)
        { if (!condition) throw new Exception(message); }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(Folder);
            DontDestroyOnLoad(gameObject);
            yield return new WaitForSecondsRealtime(1.2f);
            var menu = FindFirstObjectByType<MenuController>();
            var bridge = FindFirstObjectByType<MenuConnection>();
            while (bridge.IntroRunning) yield return null;
            var play = FindObjectsByType<MenuOption>(FindObjectsSortMode.None).First(o => o.OptionKind == MenuOption.Kind.Play);
            var roster = CharacterRoster.Load();
            Check(roster.characters.Length >= 2 && roster.characters.All(c => c.portrait != null), "Missing portrait or character");
            menu.Confirm(play);
            yield return new WaitForSecondsRealtime(.3f);
            var selection = bridge.Selection;
            Check(selection.Visible && selection.Player == 0 && menu.InputBlocked && !menu.IsAtDestination, "Play skipped selection");
            CaptureUI("Seleccion_Jugador1.png");
            yield return new WaitForSecondsRealtime(.3f);
            selection.ReadPointer(selection.CardRect(1).center, true);
            Check(selection.Focused == 1, "Mouse did not select Raúl");
            selection.ReadPointer(new Vector2(330, 275), true);
            Check(selection.Player == 1 && selection.FirstChoice == 1 && !selection.CanChoose(1), "Duplicate character was not locked");
            yield return new WaitForSecondsRealtime(.3f);
            selection.ReadPointer(selection.CardRect(1).center, true);
            Check(selection.Focused != 1 && !CharacterSession.Choose(roster, "raul", "raul"), "Duplicate selection accepted");
            CaptureUI("Seleccion_Jugador2.png");
            yield return new WaitForSecondsRealtime(.3f);
            selection.Back();
            Check(selection.Player == 0 && selection.FirstChoice == -1 && selection.CanChoose(1), "Back did not release the first choice");
            selection.Back();
            Check(!selection.Visible && !menu.InputBlocked && !menu.IsAtDestination, "Cancel leaked the menu input lock");
            Debug.Log("[SelectionQA] PASS portraits, mouse selection, duplicate lock, back and cancellation");
            menu.Confirm(play);
            yield return new WaitForSecondsRealtime(.3f);
            selection.Select(1); selection.Confirm();
            yield return new WaitForSecondsRealtime(.3f);
            selection.Select(0); selection.Confirm();
            Check(bridge.Tutorial.Visible && menu.InputBlocked && !menu.IsCameraMoving,"Tutorial did not precede door shot");
            for (int page=0;page<3;page++)
            {
                Check(bridge.Tutorial.Page==page,"Tutorial skipped a page");
                CaptureUI("Tutorial_"+page+".png");
                yield return new WaitForSecondsRealtime(.35f);
                bridge.Tutorial.ReadPointer(new Vector2(345,230));
            }
            Check(!bridge.Tutorial.Visible,"Tutorial did not close");
            bool returned=false;
            new QuickTutorial().Open(()=>returned=true);
            Check(returned,"Tutorial repeated in the same session");
            Debug.Log("[SelectionQA] PASS three tutorial pages, mouse next/start, input lock and no repeat");
            Check(!selection.Visible && menu.IsCameraMoving && menu.IsAtDestination, "Confirmed selection skipped the door shot");
            float until = Time.unscaledTime + 6;
            while (SceneManager.GetActiveScene().name != "Juego" && Time.unscaledTime < until) yield return null;
            Check(SceneManager.GetActiveScene().name == "Juego", "Door did not lead into the match");
            yield return null;
            var view = FindFirstObjectByType<TableView>();
            var screen = FindFirstObjectByType<GameScreen>();
            while(screen.EntranceRunning)yield return null;
            screen.StopAllCoroutines(); screen.enabled = false;
            view.ResetFigures();
            Check(view.guille.name.Contains("Raul_Final") && view.raul.name.Contains("Guille_Final"), "Chosen characters did not swap seats");
            Check(view.players[0].position.z < 0 && view.players[1].position.z > 0, "Characters moved back to the wrong seats");
            Check(Vector3.Dot(view.guille.model.forward, Vector3.forward) > .9f &&
                Vector3.Dot(view.raul.model.forward, Vector3.back) > .9f, "Characters face away from the table");
            for (int p = 0; p < 2; p++)
            {
                var actor = p == 0 ? view.guille : view.raul;
                var hit = actor.GetComponent<PlayerHitEffect>();
                Check(Vector3.Dot(actor.transform.up, Vector3.up) > .99f && actor.head.position.y > 1.1f,
                    "Character flipped upside down when changing seats");
                Check(actor.GetComponent<WorldHotspot>().owner == p,
                    "Aiming still identifies the character by its old seat");
                Check(hit.chair.name == "Silla_Jugador" + (p + 1) && hit.defibrillator.character == actor &&
                    hit.defibrillator.contacts.All(c => c.IsChildOf(actor.model)), "Chair or defibrillator still targets the previous character");
                view.SetSeat(p);
                view.cameraRig.SetSeat(p, true);
                yield return new WaitForSecondsRealtime(.6f);
                var arms = p == 0 ? view.firstPersonArms : view.firstPersonRaulArms;
                Check(arms.gameObject.activeSelf && arms.name.Contains(p == 0 ? "Raul" : "Guille"), "Wrong first-person arms after selection");
                CaptureWorld(view.tableCamera, "Asiento_J" + (p + 1) + ".png");
                int cues = 0; bool finished = false;
                view.Fire(p, p, true, 1, () => cues++, () => finished = true);
                until = Time.unscaledTime + 12;
                while (!finished && Time.unscaledTime < until) yield return null;
                Check(finished && cues == 1, "Self-shot or reanimation broke after swapping seats");
                view.ResetFigures();
                Check(Mathf.Sign(actor.transform.position.z) == (p == 0 ? -1 : 1), "Hit reset restored the old seat");
                var state = new MatchState(); state.StartMatch();
                state.players[p].items.Clear(); state.players[p].items.Add(ItemKind.Bebida);
                view.RefreshItems(state); view.SetSeat(p);
                yield return view.PresentItemUse(view.itemSlots[p * 8].modelInstance, ItemKind.Bebida, p);
                Check(GameObject.Find("Animacion_objeto_en_uso") == null ||
                    !GameObject.Find("Animacion_objeto_en_uso").activeInHierarchy, "Item animation leaked after swapped character use");
                Debug.Log("[SelectionQA] PASS seat=" + p + " orientation, arms, chair, self-shot, defibrillator and item animation");
            }
            var match = (MatchState)typeof(GameScreen).GetField("state", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(screen);
            match.winner = 0;
            typeof(GameScreen).GetMethod("BeginFinale", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(screen, null);
            var finale = (MatchFinale)typeof(GameScreen).GetField("finale", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(screen);
            string winner = (string)typeof(MatchFinale).GetField("winner", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(finale);
            Check(winner.Contains("RAÚL"), "Winner name is tied to the seat instead of the character");
            typeof(GameScreen).GetMethod("NewMatch", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(screen, null);
            Check(CharacterSession.PlayerOne == "raul" && view.guille.name.Contains("Raul_Final") &&
                view.players[0].position.z < 0, "Replay changed the character selection");
            Debug.Log("[SelectionQA] PASS winner name and replay preserve the selected pair");
            EditorApplication.Exit(0);
        }

        private static void CaptureUI(string file)
        {
            if (!Application.isBatchMode) ScreenCapture.CaptureScreenshot(Path.Combine(Folder, file));
        }
        private static void CaptureWorld(Camera camera, string file)
        {
            var rt = new RenderTexture(1280, 720, 24);
            camera.targetTexture = rt; camera.Render(); camera.Render();
            RenderTexture.active = rt;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
            File.WriteAllBytes(Path.Combine(Folder, file), image.EncodeToPNG());
            camera.targetTexture = null; RenderTexture.active = null;
            Destroy(image); Destroy(rt);
        }
    }
}
#endif
